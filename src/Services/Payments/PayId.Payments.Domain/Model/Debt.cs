using PayId.Shared.Domain;

namespace PayId.Payments.Domain.Model;

public enum DebtStatus { Pending, Paid }

/// <summary>Deuda pendiente con una entidad (papeletas, tributos) informada por el proveedor de deudas (US6).</summary>
public sealed class Debt : Entity
{
    private Debt() { }

    public Guid UserId { get; private set; }
    public string Creditor { get; private set; } = string.Empty;
    public string Concept { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public DebtStatus Status { get; private set; }
    public Guid? PaymentId { get; private set; }

    public static Debt Import(Guid id, Guid userId, string creditor, string concept, decimal amount, DateOnly dueDate) =>
        new() { Id = id, UserId = userId, Creditor = creditor, Concept = concept, Amount = amount, DueDate = dueDate, Status = DebtStatus.Pending };

    public void EnsurePayableBy(Guid userId)
    {
        if (UserId != userId) throw new ForbiddenException("La deuda pertenece a otro usuario.");
        if (Status == DebtStatus.Paid) throw new ConflictException("La deuda ya fue pagada.");
    }

    public void MarkPaid(Guid paymentId)
    {
        Status = DebtStatus.Paid;
        PaymentId = paymentId;
    }
}
