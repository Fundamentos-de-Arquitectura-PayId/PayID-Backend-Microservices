using System.ComponentModel.DataAnnotations;
using PayId.Payments.Domain.Model;

namespace PayId.Payments.Interfaces.Rest.Resources;

/// <summary>Recarga de tarjeta de transporte (US5).</summary>
public sealed class TopUpRequest
{
    /// <summary>Tarjeta de transporte vinculada.</summary>
    /// <example>8c6f5a52-3b1e-4a8e-9a77-0f9f2d3c4b10</example>
    [Required]
    public Guid CardId { get; init; }

    /// <summary>Monto en soles (1 a 500).</summary>
    /// <example>20.00</example>
    [Range(0.01, 100000)]
    public decimal Amount { get; init; }

    /// <summary>Medio de pago: Wallet o Card.</summary>
    /// <example>Wallet</example>
    public PaymentMethod Method { get; init; } = PaymentMethod.Wallet;

    /// <summary>Token de la tarjeta emitido por la pasarela (solo con Method = Card).</summary>
    /// <example>tok_visa_4242</example>
    public string? PaymentToken { get; init; }
}

/// <summary>Pago de deuda (US6).</summary>
public sealed class PayDebtRequest
{
    /// <summary>Medio de pago: Wallet o Card.</summary>
    /// <example>Card</example>
    public PaymentMethod Method { get; init; } = PaymentMethod.Card;

    /// <summary>Token de la tarjeta (solo con Method = Card).</summary>
    /// <example>tok_visa_4242</example>
    public string? PaymentToken { get; init; }
}

/// <summary>Recarga de billetera con tarjeta (US19).</summary>
public sealed class WalletRechargeRequest
{
    /// <summary>Monto en soles (10 a 1000).</summary>
    /// <example>100.00</example>
    [Range(0.01, 100000)]
    public decimal Amount { get; init; }

    /// <summary>Token de la tarjeta.</summary>
    /// <example>tok_visa_4242</example>
    [Required]
    public string PaymentToken { get; init; } = string.Empty;
}

/// <summary>Transferencia entre billeteras PayID (Sprint 2).</summary>
public sealed class TransferRequest
{
    /// <summary>Usuario destinatario.</summary>
    /// <example>5b1d2c3e-1111-4c5d-8e9f-a0b1c2d3e4f5</example>
    [Required]
    public Guid ToUserId { get; init; }

    /// <summary>Monto en soles (1 a 1000).</summary>
    /// <example>30.00</example>
    [Range(0.01, 100000)]
    public decimal Amount { get; init; }

    /// <summary>Descripción opcional.</summary>
    /// <example>Pasaje compartido</example>
    [MaxLength(120)]
    public string? Description { get; init; }
}

/// <summary>Vinculación de tarjeta de transporte (propuesto).</summary>
public sealed class LinkCardRequest
{
    /// <summary>Número impreso en la tarjeta.</summary>
    /// <example>1234567890123456</example>
    [Required]
    public string CardNumber { get; init; } = string.Empty;

    /// <summary>Operador: Metropolitano, Linea1, CorredorRojo o CorredorAzul.</summary>
    /// <example>Metropolitano</example>
    [Required]
    public TransportOperator Operator { get; init; }

    /// <summary>Alias visible.</summary>
    /// <example>Tarjeta trabajo</example>
    [MaxLength(60)]
    public string? Alias { get; init; }
}
