using MediatR;
using PayId.Documents.Domain.Model;
using PayId.Documents.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Documents.Application.Commands;

/// <summary>US4: inicia el trámite de renovación de un documento propio.</summary>
public sealed record RequestRenewalCommand(Guid DocumentId, Guid RequesterId, string? Notes) : IRequest<RenewalDto>;

public sealed class RequestRenewalCommandHandler(
    IDocumentRepository documents, IRenewalRepository renewals, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<RequestRenewalCommand, RenewalDto>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IRenewalRepository _renewals = renewals;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<RenewalDto> Handle(RequestRenewalCommand request, CancellationToken ct)
    {
        var document = await _documents.FindAsync(request.DocumentId, ct) ?? throw new NotFoundException("El documento no existe.");
        document.EnsureOwnedBy(request.RequesterId);
        if (await _renewals.HasOpenRenewalAsync(document.Id, ct))
            throw new ConflictException("Ya existe una renovación en curso para este documento.");
        var renewal = Renewal.Request(document, request.Notes, _clock.UtcNow);
        _renewals.Add(renewal);
        await _events.PublishAsync(new RenewalStatusChanged(renewal.Id, document.Id, document.OwnerUserId, renewal.Status.ToString()), ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return RenewalDto.From(renewal);
    }
}
