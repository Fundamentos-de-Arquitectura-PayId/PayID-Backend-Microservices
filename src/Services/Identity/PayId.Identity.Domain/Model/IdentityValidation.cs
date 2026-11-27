using PayId.Shared.Domain;

namespace PayId.Identity.Domain.Model;

public enum ValidationStatus { Pending, Verified, Rejected }

/// <summary>
/// Validación de identidad contra RENIEC (US3). Si RENIEC no responde, la validación queda Pendiente
/// y se reintenta en segundo plano.
/// </summary>
public sealed class IdentityValidation : Entity
{
    private IdentityValidation() { }

    public Guid UserId { get; private set; }
    public string Dni { get; private set; } = string.Empty;
    public Guid? DocumentId { get; private set; }
    public ValidationStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public int Attempts { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }

    public static IdentityValidation Request(Guid userId, string dni, Guid? documentId, DateTime nowUtc)
    {
        if (!UserAccount.IsValidDni(dni))
            throw new DomainException("El DNI debe tener 8 dígitos.", "invalid_dni");
        return new IdentityValidation
        {
            UserId = userId,
            Dni = dni,
            DocumentId = documentId,
            Status = ValidationStatus.Pending,
            RequestedAtUtc = nowUtc
        };
    }

    public void RegisterAttempt() => Attempts++;

    public void Verify(DateTime nowUtc)
    {
        EnsurePending();
        Status = ValidationStatus.Verified;
        Reason = null;
        ResolvedAtUtc = nowUtc;
    }

    public void Reject(string reason, DateTime nowUtc)
    {
        EnsurePending();
        Status = ValidationStatus.Rejected;
        Reason = reason;
        ResolvedAtUtc = nowUtc;
    }

    public void MarkStillPending(string reason) => Reason = reason;

    private void EnsurePending()
    {
        if (Status != ValidationStatus.Pending)
            throw new DomainException("La validación ya fue resuelta.", "validation_resolved");
    }
}
