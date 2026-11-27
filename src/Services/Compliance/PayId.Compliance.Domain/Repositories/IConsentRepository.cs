using PayId.Compliance.Domain.Model;

namespace PayId.Compliance.Domain.Repositories;

public interface IConsentRepository
{
    Task<IReadOnlyList<Consent>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task<Consent?> FindAsync(Guid userId, ConsentType type, CancellationToken ct);
    Task<IReadOnlyList<ConsentRecord>> HistoryAsync(Guid userId, CancellationToken ct);
    void Add(Consent consent);
    void AddRecord(ConsentRecord record);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
