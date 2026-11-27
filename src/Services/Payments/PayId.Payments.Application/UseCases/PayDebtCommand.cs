using MediatR;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Application.Services;
using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Application.UseCases;

/// <summary>US6: paga una deuda pendiente con billetera o tarjeta.</summary>
public sealed record PayDebtCommand(Guid UserId, string IdempotencyKey, Guid DebtId, PaymentMethod Method, string? PaymentToken) : IRequest<PaymentResult>;

public sealed class PayDebtCommandHandler(
    IPaymentRepository payments,
    IDebtRepository debts,
    ILedgerRepository ledger,
    PaymentProcessor processor,
    IEventPublisher events,
    IUnitOfWork unitOfWork,
    IClock clock) : IRequestHandler<PayDebtCommand, PaymentResult>
{
    private readonly IPaymentRepository _payments = payments;
    private readonly IDebtRepository _debts = debts;
    private readonly ILedgerRepository _ledger = ledger;
    private readonly PaymentProcessor _processor = processor;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<PaymentResult> Handle(PayDebtCommand request, CancellationToken ct)
    {
        if (await _payments.FindByIdempotencyKeyAsync(request.UserId, request.IdempotencyKey, ct) is { } previous)
            return new PaymentResult(PaymentDto.From(previous), true);

        var debt = await _debts.FindAsync(request.DebtId, ct) ?? throw new NotFoundException("La deuda no existe.");
        debt.EnsurePayableBy(request.UserId);
        var payment = Payment.Request(request.UserId, PaymentType.DebtPayment, request.Method, debt.Amount, request.IdempotencyKey, debt.Id, _clock.UtcNow);
        _payments.Add(payment);

        var charge = await _processor.ChargeAsync(payment, request.PaymentToken, ct);
        if (charge.Success)
        {
            debt.MarkPaid(payment.Id);
            await _processor.CompleteAsync(payment, charge.Reference!, ct);
            var description = $"Pago {debt.Creditor}: {debt.Concept}";
            if (payment.Method == PaymentMethod.Wallet)
            {
                var wallet = await _processor.GetOrOpenWalletAsync(request.UserId, ct);
                _ledger.Add(LedgerEntry.Record(request.UserId, payment.Id, LedgerAccounts.Wallet, "DebtPayment", -payment.Amount, wallet.Balance, description, _clock.UtcNow));
                await _events.PublishAsync(new BalanceUpdated(request.UserId, LedgerAccounts.Wallet, wallet.Balance), ct);
            }
            else
            {
                _ledger.Add(LedgerEntry.Record(request.UserId, payment.Id, LedgerAccounts.PaymentCard, "DebtPayment", -payment.Amount, null, description, _clock.UtcNow));
            }
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return new PaymentResult(PaymentDto.From(payment), false);
    }
}

/// <summary>US6: consulta las deudas pendientes en el proveedor y las sincroniza localmente.</summary>
public sealed record ListDebtsQuery(Guid UserId) : IRequest<IReadOnlyList<DebtDto>>;

public sealed class ListDebtsQueryHandler(IDebtProvider provider, IDebtRepository debts, IUnitOfWork unitOfWork) : IRequestHandler<ListDebtsQuery, IReadOnlyList<DebtDto>>
{
    private readonly IDebtProvider _provider = provider;
    private readonly IDebtRepository _debts = debts;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<IReadOnlyList<DebtDto>> Handle(ListDebtsQuery request, CancellationToken ct)
    {
        var known = (await _debts.ListByUserAsync(request.UserId, ct)).ToDictionary(d => d.Id);
        foreach (var external in await _provider.GetPendingDebtsAsync(request.UserId, ct))
        {
            if (known.ContainsKey(external.Id)) continue;
            var debt = Debt.Import(external.Id, request.UserId, external.Creditor, external.Concept, external.Amount, external.DueDate);
            _debts.Add(debt);
            known[debt.Id] = debt;
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return known.Values.OrderBy(d => d.Status).ThenBy(d => d.DueDate).Select(DebtDto.From).ToList();
    }
}
