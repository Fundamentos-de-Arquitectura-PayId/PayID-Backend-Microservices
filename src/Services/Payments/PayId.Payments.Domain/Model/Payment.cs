using PayId.Shared.Domain;

namespace PayId.Payments.Domain.Model;

public enum PaymentType { TransportTopUp, DebtPayment, WalletRecharge, WalletTransfer }

public enum PaymentMethod { Wallet, Card }

public enum PaymentStatus { Pending, Completed, Rejected }

/// <summary>
/// Pago con clave de idempotencia única por usuario. Estados: Pending → Completed | Rejected.
/// </summary>
public sealed class Payment : Entity
{
    private Payment() { }

    public Guid UserId { get; private set; }
    public PaymentType Type { get; private set; }
    public PaymentMethod Method { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Guid? TargetId { get; private set; }
    public string? Reference { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public static Payment Request(Guid userId, PaymentType type, PaymentMethod method, decimal amount, string idempotencyKey, Guid? targetId, DateTime nowUtc)
    {
        Money.EnsurePositive(amount);
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 80)
            throw new DomainException("La cabecera Idempotency-Key es obligatoria (máximo 80 caracteres).", "idempotency_key_required");
        var (min, max) = PaymentLimits.For(type);
        if (amount < min || amount > max)
            throw new DomainException($"El monto debe estar entre S/ {min:0.00} y S/ {max:0.00}.", "amount_out_of_range");
        if (type == PaymentType.WalletRecharge && method == PaymentMethod.Wallet)
            throw new DomainException("La recarga de billetera debe pagarse con tarjeta.", "invalid_method");
        return new Payment
        {
            UserId = userId,
            Type = type,
            Method = method,
            Amount = amount,
            Status = PaymentStatus.Pending,
            IdempotencyKey = idempotencyKey,
            TargetId = targetId,
            CreatedAtUtc = nowUtc
        };
    }

    public void Complete(string reference, DateTime nowUtc)
    {
        EnsurePending();
        Status = PaymentStatus.Completed;
        Reference = reference;
        CompletedAtUtc = nowUtc;
    }

    public void Reject(string reason, DateTime nowUtc)
    {
        EnsurePending();
        Status = PaymentStatus.Rejected;
        FailureReason = reason;
        CompletedAtUtc = nowUtc;
    }

    public void EnsureOwnedBy(Guid userId)
    {
        if (UserId != userId) throw new ForbiddenException("El pago pertenece a otro usuario.");
    }

    private void EnsurePending()
    {
        if (Status != PaymentStatus.Pending) throw new DomainException("El pago ya fue procesado.", "payment_processed");
    }
}

/// <summary>Límites por operación (soles).</summary>
public static class PaymentLimits
{
    public static (decimal Min, decimal Max) For(PaymentType type) => type switch
    {
        PaymentType.TransportTopUp => (1m, 500m),
        PaymentType.WalletRecharge => (10m, 1000m),
        PaymentType.WalletTransfer => (1m, 1000m),
        _ => (0.01m, 10000m)
    };
}
