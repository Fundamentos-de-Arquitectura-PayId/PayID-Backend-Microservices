using Microsoft.EntityFrameworkCore;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Domain.Model;

namespace PayId.Payments.Infrastructure.Adapters.Persistence;

public sealed class WalletRepository(PaymentsDbContext context) : IWalletRepository
{
    private readonly PaymentsDbContext _context = context;

    public async Task<Wallet?> FindByUserAsync(Guid userId, CancellationToken ct) =>
        _context.Wallets.Local.FirstOrDefault(w => w.UserId == userId) ?? await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);

    public void Add(Wallet wallet) => _context.Wallets.Add(wallet);
}

public sealed class TransportCardRepository(PaymentsDbContext context) : ITransportCardRepository
{
    private readonly PaymentsDbContext _context = context;

    public Task<TransportCard?> FindAsync(Guid id, CancellationToken ct) => _context.TransportCards.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<TransportCard>> ListByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.TransportCards.Where(c => c.UserId == userId).OrderBy(c => c.CreatedAtUtc).ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid userId, string cardNumber, CancellationToken ct) =>
        _context.TransportCards.AnyAsync(c => c.UserId == userId && c.CardNumber == cardNumber, ct);

    public void Add(TransportCard card) => _context.TransportCards.Add(card);
}

public sealed class PaymentRepository(PaymentsDbContext context) : IPaymentRepository
{
    private readonly PaymentsDbContext _context = context;

    public Task<Payment?> FindAsync(Guid id, CancellationToken ct) => _context.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Payment?> FindByIdempotencyKeyAsync(Guid userId, string key, CancellationToken ct) =>
        _context.Payments.FirstOrDefaultAsync(p => p.UserId == userId && p.IdempotencyKey == key, ct);

    public void Add(Payment payment) => _context.Payments.Add(payment);
}

public sealed class DebtRepository(PaymentsDbContext context) : IDebtRepository
{
    private readonly PaymentsDbContext _context = context;

    public Task<Debt?> FindAsync(Guid id, CancellationToken ct) => _context.Debts.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Debt>> ListByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.Debts.Where(d => d.UserId == userId).ToListAsync(ct);

    public void Add(Debt debt) => _context.Debts.Add(debt);
}

public sealed class LedgerRepository(PaymentsDbContext context) : ILedgerRepository
{
    private readonly PaymentsDbContext _context = context;

    public async Task<(IReadOnlyList<LedgerEntry> Items, int Total)> PageAsync(Guid userId, string? account, int page, int size, CancellationToken ct)
    {
        var query = _context.Ledger.Where(e => e.UserId == userId && (account == null || e.Account == account));
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(e => e.CreatedAtUtc).ThenBy(e => e.Account)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public void Add(LedgerEntry entry) => _context.Ledger.Add(entry);
}
