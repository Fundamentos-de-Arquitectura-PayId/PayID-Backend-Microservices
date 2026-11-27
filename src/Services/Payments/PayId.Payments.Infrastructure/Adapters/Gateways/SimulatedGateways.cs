using System.Security.Cryptography;
using System.Text;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Domain.Model;

namespace PayId.Payments.Infrastructure.Adapters.Gateways;

/// <summary>
/// Pasarela de pagos simulada (sandbox). Tokens de prueba:
/// "tok_declined" → rechazado; "tok_unavailable" → pasarela caída; cualquier otro → aprobado.
/// </summary>
public sealed class SimulatedPaymentGateway : IPaymentGateway
{
    public Task<GatewayChargeResult> ChargeAsync(Guid paymentId, decimal amount, string? paymentToken, CancellationToken ct) => paymentToken switch
    {
        "tok_unavailable" => throw new ExternalServiceUnavailableException("Pasarela simulada no disponible."),
        "tok_declined" => Task.FromResult(new GatewayChargeResult(false, null, "La tarjeta fue rechazada por el emisor.")),
        _ => Task.FromResult(new GatewayChargeResult(true, $"PG-{paymentId.ToString("N")[..10].ToUpperInvariant()}", null))
    };

    public Task RefundAsync(Guid paymentId, string reference, decimal amount, CancellationToken ct) => Task.CompletedTask;
}

/// <summary>Operador de transporte simulado: las tarjetas que empiezan con "0000" simulan un operador caído.</summary>
public sealed class SimulatedTransportOperatorGateway : ITransportOperatorGateway
{
    public Task<string> RechargeAsync(Guid paymentId, TransportOperator @operator, string cardNumber, decimal amount, CancellationToken ct)
    {
        if (cardNumber.StartsWith("0000", StringComparison.Ordinal))
            throw new ExternalServiceUnavailableException($"Operador {@operator} no disponible.");
        return Task.FromResult($"OP-{@operator.ToString().ToUpperInvariant()[..3]}-{paymentId.ToString("N")[..8].ToUpperInvariant()}");
    }
}

/// <summary>Proveedor de deudas simulado (SAT Lima, MTC): devuelve deudas deterministas por usuario.</summary>
public sealed class SimulatedDebtProvider : IDebtProvider
{
    public Task<IReadOnlyList<ExternalDebt>> GetPendingDebtsAsync(Guid userId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        IReadOnlyList<ExternalDebt> debts =
        [
            new(DeterministicId(userId, 1), "SAT Lima", "Papeleta de tránsito G-58", 85.00m, today.AddDays(10)),
            new(DeterministicId(userId, 2), "MTC", "Revisión técnica vehicular", 120.50m, today.AddDays(25))
        ];
        return Task.FromResult(debts);
    }

    private static Guid DeterministicId(Guid userId, int index) =>
        new(MD5.HashData(Encoding.UTF8.GetBytes($"{userId:N}-{index}")));
}
