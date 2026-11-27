using PayId.Shared.Domain;

namespace PayId.Payments.Domain.Model;

public enum TransportOperator { Metropolitano, Linea1, CorredorRojo, CorredorAzul }

/// <summary>Tarjeta de transporte vinculada a la billetera (US5).</summary>
public sealed class TransportCard : Entity
{
    private TransportCard() { }

    public Guid UserId { get; private set; }
    public string CardNumber { get; private set; } = string.Empty;
    public TransportOperator Operator { get; private set; }
    public string Alias { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static TransportCard Link(Guid userId, string cardNumber, TransportOperator @operator, string? alias, DateTime nowUtc)
    {
        cardNumber = cardNumber.Replace(" ", string.Empty);
        if (cardNumber.Length is < 8 or > 20 || !cardNumber.All(char.IsDigit))
            throw new DomainException("El número de tarjeta debe tener entre 8 y 20 dígitos.", "invalid_card_number");
        return new TransportCard
        {
            UserId = userId,
            CardNumber = cardNumber,
            Operator = @operator,
            Alias = string.IsNullOrWhiteSpace(alias) ? @operator.ToString() : alias.Trim(),
            CreatedAtUtc = nowUtc
        };
    }

    public void Recharge(decimal amount)
    {
        Money.EnsurePositive(amount);
        Balance += amount;
        Version++;
    }

    public void EnsureOwnedBy(Guid userId)
    {
        if (UserId != userId) throw new ForbiddenException("La tarjeta pertenece a otro usuario.");
    }
}
