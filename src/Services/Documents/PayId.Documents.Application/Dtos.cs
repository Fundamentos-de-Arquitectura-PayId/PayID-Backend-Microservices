using PayId.Documents.Domain.Model;

namespace PayId.Documents.Application;

public sealed record DocumentDto(Guid Id, Guid OwnerUserId, Guid? ProfileId, string Type, string Number, DateOnly? IssueDate,
    DateOnly? ExpiryDate, string Status, string? StatusReason, int? DaysToExpiry, DateTime CreatedAtUtc)
{
    public static DocumentDto From(Document d, DateOnly today) => new(d.Id, d.OwnerUserId, d.ProfileId, d.Type.ToString(), d.Number,
        d.IssueDate, d.ExpiryDate, d.Status.ToString(), d.StatusReason, d.DaysToExpiry(today), d.CreatedAtUtc);
}

public sealed record RenewalDto(Guid Id, Guid DocumentId, string Status, string? Notes, DateTime RequestedAtUtc, DateTime UpdatedAtUtc)
{
    public static RenewalDto From(Renewal r) => new(r.Id, r.DocumentId, r.Status.ToString(), r.Notes, r.RequestedAtUtc, r.UpdatedAtUtc);
}

/// <summary>Paquete firmado para consulta sin conexión (US11).</summary>
public sealed record OfflinePackageDto(Guid UserId, DateTime GeneratedAtUtc, DateTime ValidUntilUtc, IReadOnlyList<DocumentDto> Documents, string Signature, string Algorithm);
