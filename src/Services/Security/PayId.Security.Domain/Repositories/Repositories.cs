using PayId.Security.Domain.Model;

namespace PayId.Security.Domain.Repositories;

public interface IDeviceRepository
{
    Task<TrustedDevice?> FindAsync(Guid id, CancellationToken ct);
    Task<TrustedDevice?> FindByDeviceIdAsync(Guid userId, string deviceId, CancellationToken ct);
    Task<IReadOnlyList<TrustedDevice>> ListActiveAsync(Guid userId, CancellationToken ct);
    void Add(TrustedDevice device);
}

public interface IIncidentRepository
{
    Task<bool> ExistsForEventAsync(Guid sourceEventId, CancellationToken ct);
    Task<IReadOnlyList<SecurityIncident>> ListByUserAsync(Guid userId, CancellationToken ct);
    void Add(SecurityIncident incident);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
