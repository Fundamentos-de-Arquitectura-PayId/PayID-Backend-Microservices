using PayId.Shared.Domain;

namespace PayId.Documents.Domain.Model;

public enum RenewalStatus { Requested, InProgress, Completed, Cancelled }

/// <summary>Trámite de renovación de un documento (US4).</summary>
public sealed class Renewal : Entity
{
    private Renewal() { }

    public Guid DocumentId { get; private set; }
    public Guid OwnerUserId { get; private set; }
    public RenewalStatus Status { get; private set; }
    public string? Notes { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public static Renewal Request(Document document, string? notes, DateTime nowUtc)
    {
        if (document.ExpiryDate is null)
            throw new DomainException("El documento no tiene fecha de vencimiento; no requiere renovación.", "not_renewable");
        return new Renewal
        {
            DocumentId = document.Id,
            OwnerUserId = document.OwnerUserId,
            Status = RenewalStatus.Requested,
            Notes = notes,
            RequestedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public bool IsOpen => Status is RenewalStatus.Requested or RenewalStatus.InProgress;
}
