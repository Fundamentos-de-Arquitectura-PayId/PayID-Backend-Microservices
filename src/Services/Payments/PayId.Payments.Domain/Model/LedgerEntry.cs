using PayId.Shared.Domain;

namespace PayId.Payments.Domain.Model;

/// <summary>Cuentas sobre las que se registran movimientos.</summary>
public static class LedgerAccounts
{
    public const string Wallet = "WALLET";
    public const string TransportCard = "TRANSPORT_CARD";
    public const string PaymentCard = "PAYMENT_CARD";
}

/// <summary>Movimiento del historial de transacciones (US7). Monto con signo: + ingreso, − egreso.</summary>
public sealed class LedgerEntry : Entity
{
    private LedgerEntry() { }

    public Guid UserId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public string Account { get; private set; } = string.Empty;
    public string Type { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal? BalanceAfter { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    public static LedgerEntry Record(Guid userId, Guid? paymentId, string account, string type, decimal amount, decimal? balanceAfter, string description, DateTime nowUtc) =>
        new()
        {
            UserId = userId, PaymentId = paymentId, Account = account, Type = type, Amount = amount,
            BalanceAfter = balanceAfter, Description = description, CreatedAtUtc = nowUtc
        };
}
