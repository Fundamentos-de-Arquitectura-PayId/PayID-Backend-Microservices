using MediatR;
using PayId.Compliance.Domain.Model;
using PayId.Compliance.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Compliance.Application;

public sealed record ConsentDto(string Type, bool Granted, bool Mandatory, string? Version, DateTime? UpdatedAtUtc);

public sealed record ConsentRecordDto(string Type, bool Granted, string Version, DateTime RecordedAtUtc);

/// <summary>Consentimientos vigentes del usuario; los no registrados aparecen como no otorgados.</summary>
public sealed record GetConsentsQuery(Guid UserId) : IRequest<IReadOnlyList<ConsentDto>>;

public sealed class GetConsentsQueryHandler(IConsentRepository consents) : IRequestHandler<GetConsentsQuery, IReadOnlyList<ConsentDto>>
{
    private readonly IConsentRepository _consents = consents;

    public async Task<IReadOnlyList<ConsentDto>> Handle(GetConsentsQuery request, CancellationToken ct)
    {
        var current = (await _consents.ListByUserAsync(request.UserId, ct)).ToDictionary(c => c.Type);
        return Enum.GetValues<ConsentType>().Select(type => current.TryGetValue(type, out var c)
            ? new ConsentDto(type.ToString(), c.Granted, Consent.IsMandatory(type), c.Version, c.UpdatedAtUtc)
            : new ConsentDto(type.ToString(), false, Consent.IsMandatory(type), null, null)).ToList();
    }
}

/// <summary>Otorga o revoca un consentimiento y publica ConsentUpdated.</summary>
public sealed record UpdateConsentCommand(Guid UserId, ConsentType Type, bool Granted, string Version, string? IpAddress) : IRequest<ConsentDto>;

public sealed class UpdateConsentCommandHandler(IConsentRepository consents, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<UpdateConsentCommand, ConsentDto>
{
    private readonly IConsentRepository _consents = consents;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<ConsentDto> Handle(UpdateConsentCommand request, CancellationToken ct)
    {
        var consent = await _consents.FindAsync(request.UserId, request.Type, ct);
        if (consent is null)
        {
            consent = Consent.Record(request.UserId, request.Type, request.Granted, request.Version, _clock.UtcNow);
            _consents.Add(consent);
        }
        else
        {
            consent.Change(request.Granted, request.Version, _clock.UtcNow);
        }
        _consents.AddRecord(ConsentRecord.From(consent, request.IpAddress));
        await _events.PublishAsync(new ConsentUpdated(request.UserId, request.Type.ToString(), consent.Granted, consent.Version), ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return new ConsentDto(consent.Type.ToString(), consent.Granted, Consent.IsMandatory(consent.Type), consent.Version, consent.UpdatedAtUtc);
    }
}

public sealed record GetConsentHistoryQuery(Guid UserId) : IRequest<IReadOnlyList<ConsentRecordDto>>;

public sealed class GetConsentHistoryQueryHandler(IConsentRepository consents) : IRequestHandler<GetConsentHistoryQuery, IReadOnlyList<ConsentRecordDto>>
{
    private readonly IConsentRepository _consents = consents;

    public async Task<IReadOnlyList<ConsentRecordDto>> Handle(GetConsentHistoryQuery request, CancellationToken ct) =>
        (await _consents.HistoryAsync(request.UserId, ct)).Select(r => new ConsentRecordDto(r.Type.ToString(), r.Granted, r.Version, r.RecordedAtUtc)).ToList();
}
