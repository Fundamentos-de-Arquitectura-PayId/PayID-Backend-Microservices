using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Options;
using PayId.Documents.Domain.Repositories;
using PayId.Shared.Domain;

namespace PayId.Documents.Application.Queries;

/// <summary>US17: lista los documentos del usuario, opcionalmente filtrados por perfil familiar.</summary>
public sealed record ListDocumentsQuery(Guid OwnerUserId, Guid? ProfileId) : IRequest<IReadOnlyList<DocumentDto>>;

public sealed class ListDocumentsQueryHandler(IDocumentRepository documents, IClock clock) : IRequestHandler<ListDocumentsQuery, IReadOnlyList<DocumentDto>>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IClock _clock = clock;

    public async Task<IReadOnlyList<DocumentDto>> Handle(ListDocumentsQuery request, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        return (await _documents.ListByOwnerAsync(request.OwnerUserId, request.ProfileId, ct)).Select(d => DocumentDto.From(d, today)).ToList();
    }
}

/// <summary>US17: detalle de un documento propio.</summary>
public sealed record GetDocumentQuery(Guid DocumentId, Guid RequesterId) : IRequest<DocumentDto>;

public sealed class GetDocumentQueryHandler(IDocumentRepository documents, IClock clock) : IRequestHandler<GetDocumentQuery, DocumentDto>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IClock _clock = clock;

    public async Task<DocumentDto> Handle(GetDocumentQuery request, CancellationToken ct)
    {
        var document = await _documents.FindAsync(request.DocumentId, ct) ?? throw new NotFoundException("El documento no existe.");
        document.EnsureOwnedBy(request.RequesterId);
        return DocumentDto.From(document, DateOnly.FromDateTime(_clock.UtcNow));
    }
}

/// <summary>US4: estado de una renovación propia.</summary>
public sealed record GetRenewalQuery(Guid RenewalId, Guid RequesterId) : IRequest<RenewalDto>;

public sealed class GetRenewalQueryHandler(IRenewalRepository renewals) : IRequestHandler<GetRenewalQuery, RenewalDto>
{
    private readonly IRenewalRepository _renewals = renewals;

    public async Task<RenewalDto> Handle(GetRenewalQuery request, CancellationToken ct)
    {
        var renewal = await _renewals.FindAsync(request.RenewalId, ct) ?? throw new NotFoundException("La renovación no existe.");
        if (renewal.OwnerUserId != request.RequesterId) throw new ForbiddenException("La renovación pertenece a otro usuario.");
        return RenewalDto.From(renewal);
    }
}

public sealed class OfflinePackageOptions
{
    public const string Section = "OfflinePackage";
    /// <summary>Clave HMAC (OfflinePackage__SigningKey). Si está vacía se usa JwtSettings__Secret.</summary>
    public string? SigningKey { get; set; }
    public int ValidityHours { get; set; } = 72;
}

/// <summary>US11: paquete firmado (HMAC-SHA256) con los documentos activos para consultarlos sin conexión.</summary>
public sealed record GetOfflinePackageQuery(Guid UserId) : IRequest<OfflinePackageDto>;

public sealed class GetOfflinePackageQueryHandler(IDocumentRepository documents, IClock clock, IOptions<OfflinePackageOptions> options)
    : IRequestHandler<GetOfflinePackageQuery, OfflinePackageDto>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IClock _clock = clock;
    private readonly OfflinePackageOptions _options = options.Value;

    public async Task<OfflinePackageDto> Handle(GetOfflinePackageQuery request, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var items = (await _documents.ListByOwnerAsync(request.UserId, null, ct))
            .Where(d => d.Status == Domain.Model.DocumentStatus.Active)
            .Select(d => DocumentDto.From(d, today)).ToList();
        var validUntil = now.AddHours(_options.ValidityHours);
        var payload = JsonSerializer.Serialize(new { request.UserId, GeneratedAtUtc = now, ValidUntilUtc = validUntil, Documents = items });
        var key = Encoding.UTF8.GetBytes(_options.SigningKey ?? throw new InvalidOperationException("Falta la clave de firma del paquete offline."));
        var signature = Convert.ToBase64String(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload)));
        return new OfflinePackageDto(request.UserId, now, validUntil, items, signature, "HMAC-SHA256");
    }
}
