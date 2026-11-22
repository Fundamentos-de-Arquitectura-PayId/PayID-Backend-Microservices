using PayId.Shared.Domain;

namespace PayId.Payments.Domain.Model;

/// <summary>Billetera en soles del usuario (US19). Usa control de concurrencia optimista (Version).</summary>
public sealed class Wallet : Entity
{
    private Wallet() { }

    public Guid UserId { get; private set; }
    public decimal Balance { get; private set; }
    public string Currency { get; private set; } = "PEN";
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static Wallet Open(Guid userId, DateTime nowUtc) => new() { UserId = userId, CreatedAtUtc = nowUtc };

    public void Credit(decimal amount)
    {
        Money.EnsurePositive(amount);
        Balance += amount;
        Version++;
    }

    public void Debit(decimal amount)
    {
        Money.EnsurePositive(amount);
        if (Balance < amount) throw new DomainException("Saldo insuficiente en la billetera.", "insufficient_funds");
        Balance -= amount;
        Version++;
    }
}

public static class Money
{
    public static void EnsurePositive(decimal amount)
    {
        if (amount <= 0) throw new DomainException("El monto debe ser mayor a cero.", "invalid_amount");
        if (decimal.Round(amount, 2) != amount) throw new DomainException("El monto admite como máximo 2 decimales.", "invalid_amount");
    }
}
