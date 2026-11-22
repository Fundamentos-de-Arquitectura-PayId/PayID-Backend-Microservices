using MediatR;
using PayId.Payments.Application.Ports.Out;
using PayId.Shared.Application;
using PayId.Shared.Domain;

namespace PayId.Payments.Application.UseCases;

public sealed record GetPaymentQuery(Guid PaymentId, Guid RequesterId) : IRequest<PaymentDto>;

public sealed class GetPaymentQueryHandler(IPaymentRepository payments) : IRequestHandler<GetPaymentQuery, PaymentDto>
{
    private readonly IPaymentRepository _payments = payments;

    public async Task<PaymentDto> Handle(GetPaymentQuery request, CancellationToken ct)
    {
        var payment = await _payments.FindAsync(request.PaymentId, ct) ?? throw new NotFoundException("El pago no existe.");
        payment.EnsureOwnedBy(request.RequesterId);
        return PaymentDto.From(payment);
    }
}

public sealed record GetWalletBalanceQuery(Guid UserId) : IRequest<WalletBalanceDto>;

public sealed class GetWalletBalanceQueryHandler(IWalletRepository wallets) : IRequestHandler<GetWalletBalanceQuery, WalletBalanceDto>
{
    private readonly IWalletRepository _wallets = wallets;

    public async Task<WalletBalanceDto> Handle(GetWalletBalanceQuery request, CancellationToken ct)
    {
        var wallet = await _wallets.FindByUserAsync(request.UserId, ct);
        return new WalletBalanceDto(request.UserId, wallet?.Balance ?? 0m, wallet?.Currency ?? "PEN");
    }
}

public sealed record ListTransportCardsQuery(Guid UserId) : IRequest<IReadOnlyList<TransportCardDto>>;

public sealed class ListTransportCardsQueryHandler(ITransportCardRepository cards) : IRequestHandler<ListTransportCardsQuery, IReadOnlyList<TransportCardDto>>
{
    private readonly ITransportCardRepository _cards = cards;

    public async Task<IReadOnlyList<TransportCardDto>> Handle(ListTransportCardsQuery request, CancellationToken ct) =>
        (await _cards.ListByUserAsync(request.UserId, ct)).Select(TransportCardDto.From).ToList();
}

/// <summary>US7: historial paginado (más reciente primero). Account = WALLET filtra solo la billetera.</summary>
public sealed record ListTransactionsQuery(Guid UserId, string? Account, int Page, int Size) : IRequest<PagedResult<TransactionDto>>;

public sealed class ListTransactionsQueryHandler(ILedgerRepository ledger) : IRequestHandler<ListTransactionsQuery, PagedResult<TransactionDto>>
{
    private readonly ILedgerRepository _ledger = ledger;

    public async Task<PagedResult<TransactionDto>> Handle(ListTransactionsQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Size, 1, 100);
        var (items, total) = await _ledger.PageAsync(request.UserId, request.Account, page, size, ct);
        return new PagedResult<TransactionDto>(items.Select(TransactionDto.From).ToList(), page, size, total);
    }
}
