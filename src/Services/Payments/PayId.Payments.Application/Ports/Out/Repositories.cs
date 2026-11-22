using PayId.Payments.Domain.Model;

namespace PayId.Payments.Application.Ports.Out;

public interface IWalletRepository
{
    Task<Wallet?> FindByUserAsync(Guid userId, CancellationToken ct);
    void Add(Wallet wallet);
}

public interface ITransportCardRepository
{
    Task<TransportCard?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<TransportCard>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task<bool> ExistsAsync(Guid userId, string cardNumber, CancellationToken ct);
    void Add(TransportCard card);
}

public interface IPaymentRepository
{
    Task<Payment?> FindAsync(Guid id, CancellationToken ct);
    Task<Payment?> FindByIdempotencyKeyAsync(Guid userId, string key, CancellationToken ct);
    void Add(Payment payment);
}

public interface IDebtRepository
{
    Task<Debt?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Debt>> ListByUserAsync(Guid userId, CancellationToken ct);
    void Add(Debt debt);
}

public interface ILedgerRepository
{
    Task<(IReadOnlyList<LedgerEntry> Items, int Total)> PageAsync(Guid userId, string? account, int page, int size, CancellationToken ct);
    void Add(LedgerEntry entry);
}

/// <summary>Confirma la transacción; traduce conflictos de concurrencia o duplicados a ConflictException.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
