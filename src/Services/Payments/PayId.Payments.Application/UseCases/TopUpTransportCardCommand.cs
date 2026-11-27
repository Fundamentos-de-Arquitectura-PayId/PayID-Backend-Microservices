using MediatR;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Application.Services;
using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Application.UseCases;

/// <summary>US5: recarga de tarjeta de transporte con billetera o tarjeta, idempotente por Idempotency-Key.</summary>
public sealed record TopUpTransportCardCommand(Guid UserId, string IdempotencyKey, Guid CardId, decimal Amount, PaymentMethod Method, string? PaymentToken)
    : IRequest<PaymentResult>;

public sealed class TopUpTransportCardCommandHandler(
    IPaymentRepository payments,
    ITransportCardRepository cards,
    ILedgerRepository ledger,
    ITransportOperatorGateway transportOperator,
    PaymentProcessor processor,
    IEventPublisher events,
    IUnitOfWork unitOfWork,
    IClock clock) : IRequestHandler<TopUpTransportCardCommand, PaymentResult>
{
    private readonly IPaymentRepository _payments = payments;
    private readonly ITransportCardRepository _cards = cards;
    private readonly ILedgerRepository _ledger = ledger;
    private readonly ITransportOperatorGateway _operator = transportOperator;
    private readonly PaymentProcessor _processor = processor;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<PaymentResult> Handle(TopUpTransportCardCommand request, CancellationToken ct)
    {
        if (await _payments.FindByIdempotencyKeyAsync(request.UserId, request.IdempotencyKey, ct) is { } previous)
            return new PaymentResult(PaymentDto.From(previous), true);

        var card = await _cards.FindAsync(request.CardId, ct) ?? throw new NotFoundException("La tarjeta de transporte no existe.");
        card.EnsureOwnedBy(request.UserId);
        var now = _clock.UtcNow;
        var payment = Payment.Request(request.UserId, PaymentType.TransportTopUp, request.Method, request.Amount, request.IdempotencyKey, card.Id, now);
        _payments.Add(payment);

        var charge = await _processor.ChargeAsync(payment, request.PaymentToken, ct);
        if (charge.Success)
        {
            try
            {
                var operatorReference = await _operator.RechargeAsync(payment.Id, card.Operator, card.CardNumber, payment.Amount, ct);
                card.Recharge(payment.Amount);
                await _processor.CompleteAsync(payment, operatorReference, ct);
                await RecordMovementsAsync(payment, card, ct);
            }
            catch (ExternalServiceUnavailableException)
            {
                await _processor.CompensateAsync(payment, charge, "El operador de transporte no respondió; se devolvió el monto.", ct);
            }
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return new PaymentResult(PaymentDto.From(payment), false);
    }

    private async Task RecordMovementsAsync(Payment payment, TransportCard card, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var description = $"Recarga {card.Operator} ({card.Alias})";
        if (payment.Method == PaymentMethod.Wallet)
        {
            var wallet = await _processor.GetOrOpenWalletAsync(payment.UserId, ct);
            _ledger.Add(LedgerEntry.Record(payment.UserId, payment.Id, LedgerAccounts.Wallet, "TransportTopUp", -payment.Amount, wallet.Balance, description, now));
            await _events.PublishAsync(new BalanceUpdated(payment.UserId, LedgerAccounts.Wallet, wallet.Balance), ct);
        }
        else
        {
            _ledger.Add(LedgerEntry.Record(payment.UserId, payment.Id, LedgerAccounts.PaymentCard, "TransportTopUp", -payment.Amount, null, description, now));
        }
        _ledger.Add(LedgerEntry.Record(payment.UserId, payment.Id, LedgerAccounts.TransportCard, "TransportTopUp", payment.Amount, card.Balance, description, now));
        await _events.PublishAsync(new BalanceUpdated(payment.UserId, $"{LedgerAccounts.TransportCard}:{card.Id}", card.Balance), ct);
    }
}
