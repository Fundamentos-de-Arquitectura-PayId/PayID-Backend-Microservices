using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Application.Services;

public sealed record ChargeOutcome(bool Success, string? Reference, string? FailureReason);

/// <summary>
/// Cobra un pago con billetera o tarjeta y publica PaymentRequested/Approved/Rejected.
/// Si un paso posterior falla, <see cref="CompensateAsync"/> devuelve el dinero (saga local).
/// </summary>
public sealed class PaymentProcessor(IPaymentGateway gateway, IWalletRepository wallets, IEventPublisher events, IClock clock)
{
    private readonly IPaymentGateway _gateway = gateway;
    private readonly IWalletRepository _wallets = wallets;
    private readonly IEventPublisher _events = events;
    private readonly IClock _clock = clock;

    public async Task<Wallet> GetOrOpenWalletAsync(Guid userId, CancellationToken ct)
    {
        var wallet = await _wallets.FindByUserAsync(userId, ct);
        if (wallet is not null) return wallet;
        wallet = Wallet.Open(userId, _clock.UtcNow);
        _wallets.Add(wallet);
        return wallet;
    }

    public async Task<ChargeOutcome> ChargeAsync(Payment payment, string? paymentToken, CancellationToken ct)
    {
        await _events.PublishAsync(new PaymentRequested(payment.Id, payment.UserId, payment.Type.ToString(), payment.Amount), ct);
        ChargeOutcome outcome;
        if (payment.Method == PaymentMethod.Wallet)
        {
            var wallet = await GetOrOpenWalletAsync(payment.UserId, ct);
            try
            {
                wallet.Debit(payment.Amount);
                outcome = new ChargeOutcome(true, $"WAL-{payment.Id.ToString("N")[..10].ToUpperInvariant()}", null);
            }
            catch (DomainException ex) when (ex.Code == "insufficient_funds")
            {
                outcome = new ChargeOutcome(false, null, ex.Message);
            }
        }
        else
        {
            try
            {
                var result = await _gateway.ChargeAsync(payment.Id, payment.Amount, paymentToken, ct);
                outcome = new ChargeOutcome(result.Approved, result.Reference, result.DeclineReason);
            }
            catch (ExternalServiceUnavailableException)
            {
                outcome = new ChargeOutcome(false, null, "La pasarela de pagos no está disponible. Intente nuevamente.");
            }
        }

        if (outcome.Success)
            await _events.PublishAsync(new PaymentApproved(payment.Id, payment.UserId, payment.Type.ToString(), payment.Amount), ct);
        else
            await RejectAsync(payment, outcome.FailureReason!, ct);
        return outcome;
    }

    /// <summary>Devuelve el monto cobrado cuando falla un paso posterior al cobro.</summary>
    public async Task CompensateAsync(Payment payment, ChargeOutcome charge, string reason, CancellationToken ct)
    {
        if (payment.Method == PaymentMethod.Wallet)
            (await GetOrOpenWalletAsync(payment.UserId, ct)).Credit(payment.Amount);
        else
            await _gateway.RefundAsync(payment.Id, charge.Reference!, payment.Amount, ct);
        await RejectAsync(payment, reason, ct);
    }

    public async Task RejectAsync(Payment payment, string reason, CancellationToken ct)
    {
        payment.Reject(reason, _clock.UtcNow);
        await _events.PublishAsync(new PaymentRejected(payment.Id, payment.UserId, payment.Type.ToString(), payment.Amount, reason), ct);
    }

    public async Task CompleteAsync(Payment payment, string reference, CancellationToken ct)
    {
        payment.Complete(reference, _clock.UtcNow);
        await _events.PublishAsync(new PaymentCompleted(payment.Id, payment.UserId, payment.Type.ToString(), payment.Amount, reference), ct);
    }
}
