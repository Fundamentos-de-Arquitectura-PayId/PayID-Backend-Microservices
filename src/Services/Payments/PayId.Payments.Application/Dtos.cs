using PayId.Payments.Domain.Model;

namespace PayId.Payments.Application;

public sealed record PaymentDto(Guid Id, string Type, string Method, decimal Amount, string Status, Guid? TargetId, string? Reference,
    string? FailureReason, DateTime CreatedAtUtc, DateTime? CompletedAtUtc)
{
    public static PaymentDto From(Payment p) => new(p.Id, p.Type.ToString(), p.Method.ToString(), p.Amount, p.Status.ToString(), p.TargetId,
        p.Reference, p.FailureReason, p.CreatedAtUtc, p.CompletedAtUtc);
}

/// <summary>Resultado de un comando de pago: Replayed = true cuando la clave de idempotencia ya se había usado.</summary>
public sealed record PaymentResult(PaymentDto Payment, bool Replayed);

public sealed record TransportCardDto(Guid Id, string CardNumber, string Operator, string Alias, decimal Balance)
{
    public static TransportCardDto From(TransportCard c) => new(c.Id, "****" + c.CardNumber[^4..], c.Operator.ToString(), c.Alias, c.Balance);
}

public sealed record WalletBalanceDto(Guid UserId, decimal Balance, string Currency);

public sealed record DebtDto(Guid Id, string Creditor, string Concept, decimal Amount, DateOnly DueDate, string Status)
{
    public static DebtDto From(Debt d) => new(d.Id, d.Creditor, d.Concept, d.Amount, d.DueDate, d.Status.ToString());
}

public sealed record TransactionDto(Guid Id, Guid? PaymentId, string Account, string Type, decimal Amount, decimal? BalanceAfter, string Description, DateTime CreatedAtUtc)
{
    public static TransactionDto From(LedgerEntry e) => new(e.Id, e.PaymentId, e.Account, e.Type, e.Amount, e.BalanceAfter, e.Description, e.CreatedAtUtc);
}
