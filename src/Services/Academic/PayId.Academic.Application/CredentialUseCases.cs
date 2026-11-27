using MediatR;
using PayId.Academic.Domain.Model;
using PayId.Academic.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Academic.Application;

public sealed record CredentialDto(Guid Id, string University, string DegreeName, string DegreeType, string DiplomaCode, string Status, string? StatusReason,
    DateTime RequestedAtUtc, DateTime? VerifiedAtUtc)
{
    public static CredentialDto From(AcademicCredential c) => new(c.Id, c.University, c.DegreeName, c.DegreeType.ToString(), c.DiplomaCode,
        c.Status.ToString(), c.StatusReason, c.RequestedAtUtc, c.VerifiedAtUtc);
}

/// <summary>Registra una credencial académica y la verifica con SUNEDU.</summary>
public sealed record RegisterCredentialCommand(Guid UserId, string University, string DegreeName, DegreeType DegreeType, string DiplomaCode) : IRequest<CredentialDto>;

public sealed class RegisterCredentialCommandHandler(ICredentialRepository credentials, ISuneduGateway sunedu, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<RegisterCredentialCommand, CredentialDto>
{
    private readonly ICredentialRepository _credentials = credentials;
    private readonly ISuneduGateway _sunedu = sunedu;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<CredentialDto> Handle(RegisterCredentialCommand request, CancellationToken ct)
    {
        var credential = AcademicCredential.Request(request.UserId, request.University, request.DegreeName, request.DegreeType, request.DiplomaCode, _clock.UtcNow);
        if (await _credentials.ExistsAsync(request.UserId, credential.DiplomaCode, ct)) throw new ConflictException("La credencial ya está registrada.");
        _credentials.Add(credential);
        try
        {
            var result = await _sunedu.VerifyAsync(credential.DiplomaCode, credential.University, ct);
            if (result.Found) credential.Verify(_clock.UtcNow);
            else credential.Reject(result.Reason ?? "El diploma no figura en SUNEDU.");
            await _events.PublishAsync(new AcademicCredentialVerified(credential.Id, request.UserId, credential.University, credential.Status.ToString()), ct);
        }
        catch (SuneduUnavailableException)
        {
            credential.KeepPending("SUNEDU no disponible; se reintentará.");
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return CredentialDto.From(credential);
    }
}

public sealed record ListCredentialsQuery(Guid UserId) : IRequest<IReadOnlyList<CredentialDto>>;

public sealed class ListCredentialsQueryHandler(ICredentialRepository credentials) : IRequestHandler<ListCredentialsQuery, IReadOnlyList<CredentialDto>>
{
    private readonly ICredentialRepository _credentials = credentials;

    public async Task<IReadOnlyList<CredentialDto>> Handle(ListCredentialsQuery request, CancellationToken ct) =>
        (await _credentials.ListByUserAsync(request.UserId, ct)).Select(CredentialDto.From).ToList();
}

public sealed record GetCredentialQuery(Guid Id, Guid RequesterId) : IRequest<CredentialDto>;

public sealed class GetCredentialQueryHandler(ICredentialRepository credentials) : IRequestHandler<GetCredentialQuery, CredentialDto>
{
    private readonly ICredentialRepository _credentials = credentials;

    public async Task<CredentialDto> Handle(GetCredentialQuery request, CancellationToken ct)
    {
        var credential = await _credentials.FindAsync(request.Id, ct) ?? throw new NotFoundException("La credencial no existe.");
        credential.EnsureOwnedBy(request.RequesterId);
        return CredentialDto.From(credential);
    }
}
