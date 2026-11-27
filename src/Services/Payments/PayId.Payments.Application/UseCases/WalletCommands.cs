using MediatR;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Application.Services;
using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Application.UseCases;

/// <summary>US19: recarga la billetera con tarjeta (pasarela de pagos).</summary>
public sealed record RechargeWalletCommand(Guid UserId, string IdempotencyKey, decimal Amount, string? PaymentToken) : IRequest<PaymentResult>;

public sealed class RechargeWalletCommandHandler(
    IPaymentRepository payments, ILedgerRepository ledger, PaymentProcessor processor, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<RechargeWalletCommand, PaymentResult>
{
    private readonly IPaymentRepository _payments = payments;
    private readonly ILedgerRepository _ledger = ledger;
    private readonly PaymentProcessor _processor = processor;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<PaymentResult> Handle(RechargeWalletCommand request, CancellationToken ct)
    {
        if (await _payments.FindByIdempotencyKeyAsync(request.UserId, request.IdempotencyKey, ct) is { } previous)
            return new PaymentResult(PaymentDto.From(previous), true);

        var payment = Payment.Request(request.UserId, PaymentType.WalletRecharge, PaymentMethod.Card, request.Amount, request.IdempotencyKey, null, _clock.UtcNow);
        _payments.Add(payment);
        var charge = await _processor.ChargeAsync(payment, request.PaymentToken, ct);
        if (charge.Success)
        {
            var wallet = await _processor.GetOrOpenWalletAsync(request.UserId, ct);
            wallet.Credit(payment.Amount);
            await _processor.CompleteAsync(payment, charge.Reference!, ct);
            _ledger.Add(LedgerEntry.Record(request.UserId, payment.Id, LedgerAccounts.Wallet, "WalletRecharge", payment.Amount, wallet.Balance, "Recarga de billetera", _clock.UtcNow));
            await _events.PublishAsync(new BalanceUpdated(request.UserId, LedgerAccounts.Wallet, wallet.Balance), ct);
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return new PaymentResult(PaymentDto.From(payment), false);
    }
}

/// <summary>Sprint 2: transferencia entre billeteras PayID.</summary>
public sealed record TransferCommand(Guid UserId, string IdempotencyKey, Guid ToUserId, decimal Amount, string? Description) : IRequest<PaymentResult>;

public sealed class TransferCommandHandler(
    IPaymentRepository payments, ILedgerRepository ledger, PaymentProcessor processor, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<TransferCommand, PaymentResult>
{
    private readonly IPaymentRepository _payments = payments;
    private readonly ILedgerRepository _ledger = ledger;
    private readonly PaymentProcessor _processor = processor;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<PaymentResult> Handle(TransferCommand request, CancellationToken ct)
    {
        if (request.ToUserId == request.UserId) throw new DomainException("No puede transferirse a sí mismo.", "self_transfer");
        if (await _payments.FindByIdempotencyKeyAsync(request.UserId, request.IdempotencyKey, ct) is { } previous)
            return new PaymentResult(PaymentDto.From(previous), true);

        var payment = Payment.Request(request.UserId, PaymentType.WalletTransfer, PaymentMethod.Wallet, request.Amount, request.IdempotencyKey, request.ToUserId, _clock.UtcNow);
        _payments.Add(payment);
        var charge = await _processor.ChargeAsync(payment, null, ct);
        if (charge.Success)
        {
            var now = _clock.UtcNow;
            var from = await _processor.GetOrOpenWalletAsync(request.UserId, ct);
            var to = await _processor.GetOrOpenWalletAsync(request.ToUserId, ct);
            to.Credit(payment.Amount);
            await _processor.CompleteAsync(payment, charge.Reference!, ct);
            var description = string.IsNullOrWhiteSpace(request.Description) ? "Transferencia PayID" : request.Description.Trim();
            _ledger.Add(LedgerEntry.Record(request.UserId, payment.Id, LedgerAccounts.Wallet, "TransferOut", -payment.Amount, from.Balance, description, now));
            _ledger.Add(LedgerEntry.Record(request.ToUserId, payment.Id, LedgerAccounts.Wallet, "TransferIn", payment.Amount, to.Balance, description, now));
            await _events.PublishAsync(new BalanceUpdated(request.UserId, LedgerAccounts.Wallet, from.Balance), ct);
            await _events.PublishAsync(new BalanceUpdated(request.ToUserId, LedgerAccounts.Wallet, to.Balance), ct);
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return new PaymentResult(PaymentDto.From(payment), false);
    }
}

/// <summary>US5: vincula una tarjeta de transporte a la billetera.</summary>
public sealed record LinkTransportCardCommand(Guid UserId, string CardNumber, TransportOperator Operator, string? Alias) : IRequest<TransportCardDto>;

public sealed class LinkTransportCardCommandHandler(ITransportCardRepository cards, IUnitOfWork unitOfWork, IClock clock) : IRequestHandler<LinkTransportCardCommand, TransportCardDto>
{
    private readonly ITransportCardRepository _cards = cards;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<TransportCardDto> Handle(LinkTransportCardCommand request, CancellationToken ct)
    {
        var card = TransportCard.Link(request.UserId, request.CardNumber, request.Operator, request.Alias, _clock.UtcNow);
        if (await _cards.ExistsAsync(request.UserId, card.CardNumber, ct)) throw new ConflictException("La tarjeta ya está vinculada.");
        _cards.Add(card);
        await _unitOfWork.SaveChangesAsync(ct);
        return TransportCardDto.From(card);
    }
}

/// <summary>Crea la billetera al consumir UserRegistered (idempotente).</summary>
public sealed record OpenWalletCommand(Guid UserId) : IRequest;

public sealed class OpenWalletCommandHandler(PaymentProcessor processor, IUnitOfWork unitOfWork) : IRequestHandler<OpenWalletCommand>
{
    private readonly PaymentProcessor _processor = processor;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task Handle(OpenWalletCommand request, CancellationToken ct)
    {
        await _processor.GetOrOpenWalletAsync(request.UserId, ct);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}
