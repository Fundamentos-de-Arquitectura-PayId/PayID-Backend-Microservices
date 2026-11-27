using PayId.Payments.Domain.Model;

namespace PayId.Payments.Application.Ports.Out;

public sealed record GatewayChargeResult(bool Approved, string? Reference, string? DeclineReason);

/// <summary>La pasarela o el operador no respondió (timeout, circuito abierto).</summary>
public sealed class ExternalServiceUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Puerto de salida hacia la pasarela de pagos con tarjeta. La clave de idempotencia evita cobros duplicados en reintentos.</summary>
public interface IPaymentGateway
{
    Task<GatewayChargeResult> ChargeAsync(Guid paymentId, decimal amount, string? paymentToken, CancellationToken ct);
    Task RefundAsync(Guid paymentId, string reference, decimal amount, CancellationToken ct);
}

/// <summary>Puerto de salida hacia el operador de transporte (Metropolitano, Línea 1, corredores).</summary>
public interface ITransportOperatorGateway
{
    Task<string> RechargeAsync(Guid paymentId, TransportOperator @operator, string cardNumber, decimal amount, CancellationToken ct);
}

public sealed record ExternalDebt(Guid Id, string Creditor, string Concept, decimal Amount, DateOnly DueDate);

/// <summary>Puerto de salida hacia las entidades que informan deudas (SAT, MTC).</summary>
public interface IDebtProvider
{
    Task<IReadOnlyList<ExternalDebt>> GetPendingDebtsAsync(Guid userId, CancellationToken ct);
}
