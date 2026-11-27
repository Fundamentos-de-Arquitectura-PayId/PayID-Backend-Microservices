using System.Text.RegularExpressions;
using PayId.Shared.Domain;

namespace PayId.Documents.Domain.Model;

public enum DocumentType { DNI, Passport, DriverLicense, ForeignerCard, StudentCard, Other }

public enum DocumentStatus { PendingValidation, Active, Rejected, Expired }

/// <summary>
/// Documento digital del titular o de un perfil familiar (US3, US17).
/// El DNI queda en PendingValidation hasta que Identidad confirme la validación con RENIEC.
/// </summary>
public sealed partial class Document : Entity
{
    /// <summary>Días de anticipación para alertar el vencimiento (US9).</summary>
    public const int ExpiryAlertDays = 30;

    private Document() { }

    public Guid OwnerUserId { get; private set; }
    public Guid? ProfileId { get; private set; }
    public DocumentType Type { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public DateOnly? IssueDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public DocumentStatus Status { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ExpiryAlertSentAtUtc { get; private set; }
    public bool IsDeleted { get; private set; }

    public static Document Register(Guid ownerUserId, Guid? profileId, DocumentType type, string number,
        DateOnly? issueDate, DateOnly? expiryDate, DateTime nowUtc)
    {
        number = number.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(number) || number.Length > 20)
            throw new DomainException("El número de documento es obligatorio (máximo 20 caracteres).", "invalid_number");
        if (type == DocumentType.DNI && !DniRegex().IsMatch(number))
            throw new DomainException("El DNI debe tener 8 dígitos.", "invalid_dni");
        if (issueDate.HasValue && expiryDate.HasValue && expiryDate <= issueDate)
            throw new DomainException("La fecha de vencimiento debe ser posterior a la de emisión.", "invalid_dates");
        var today = DateOnly.FromDateTime(nowUtc);
        var status = type == DocumentType.DNI ? DocumentStatus.PendingValidation : DocumentStatus.Active;
        if (expiryDate.HasValue && expiryDate.Value < today) status = DocumentStatus.Expired;
        return new Document
        {
            OwnerUserId = ownerUserId,
            ProfileId = profileId,
            Type = type,
            Number = number,
            IssueDate = issueDate,
            ExpiryDate = expiryDate,
            Status = status,
            CreatedAtUtc = nowUtc
        };
    }

    public void MarkValidated()
    {
        if (Status == DocumentStatus.PendingValidation) { Status = DocumentStatus.Active; StatusReason = null; }
    }

    public void MarkRejected(string reason)
    {
        if (Status == DocumentStatus.PendingValidation) { Status = DocumentStatus.Rejected; StatusReason = reason; }
    }

    public int? DaysToExpiry(DateOnly today) => ExpiryDate.HasValue ? ExpiryDate.Value.DayNumber - today.DayNumber : null;

    /// <summary>True si vence dentro de la ventana de alerta y aún no se avisó.</summary>
    public bool NeedsExpiryAlert(DateOnly today) =>
        Status == DocumentStatus.Active && ExpiryAlertSentAtUtc is null && DaysToExpiry(today) is >= 0 and <= ExpiryAlertDays;

    public void MarkExpiryAlertSent(DateTime nowUtc) => ExpiryAlertSentAtUtc = nowUtc;

    public bool HasExpired(DateOnly today) => Status != DocumentStatus.Expired && ExpiryDate.HasValue && ExpiryDate.Value < today;

    public void Expire() => Status = DocumentStatus.Expired;

    public void Delete() => IsDeleted = true;

    public void EnsureOwnedBy(Guid userId)
    {
        if (OwnerUserId != userId) throw new ForbiddenException("El documento pertenece a otro usuario.");
    }

    [GeneratedRegex(@"^\d{8}$")]
    private static partial Regex DniRegex();
}
