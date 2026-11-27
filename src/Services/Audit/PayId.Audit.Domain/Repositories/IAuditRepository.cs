using PayId.Audit.Domain.Model;

namespace PayId.Audit.Domain.Repositories;

public sealed record AuditFilter(Guid? UserId, string? EventType, DateTime? FromUtc, DateTime? ToUtc);

public interface IAuditRepository
{
    Task<bool> ExistsAsync(Guid eventId, CancellationToken ct);
    Task<(IReadOnlyList<AuditEntry> Items, int Total)> PageAsync(AuditFilter filter, int page, int size, CancellationToken ct);
    Task AppendAsync(AuditEntry entry, CancellationToken ct);
}
