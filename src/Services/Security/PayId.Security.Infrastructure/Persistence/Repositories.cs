using Microsoft.EntityFrameworkCore;
using PayId.Security.Domain.Model;
using PayId.Security.Domain.Repositories;

namespace PayId.Security.Infrastructure.Persistence;

public sealed class DeviceRepository(SecurityDbContext context) : IDeviceRepository
{
    private readonly SecurityDbContext _context = context;

    public Task<TrustedDevice?> FindAsync(Guid id, CancellationToken ct) => _context.Devices.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<TrustedDevice?> FindByDeviceIdAsync(Guid userId, string deviceId, CancellationToken ct) =>
        _context.Devices.FirstOrDefaultAsync(d => d.UserId == userId && d.DeviceId == deviceId && !d.Revoked, ct);

    public async Task<IReadOnlyList<TrustedDevice>> ListActiveAsync(Guid userId, CancellationToken ct) =>
        await _context.Devices.Where(d => d.UserId == userId && !d.Revoked).OrderByDescending(d => d.LastSeenAtUtc).ToListAsync(ct);

    public void Add(TrustedDevice device) => _context.Devices.Add(device);
}

public sealed class IncidentRepository(SecurityDbContext context) : IIncidentRepository
{
    private readonly SecurityDbContext _context = context;

    public Task<bool> ExistsForEventAsync(Guid sourceEventId, CancellationToken ct) => _context.Incidents.AnyAsync(i => i.SourceEventId == sourceEventId, ct);

    public async Task<IReadOnlyList<SecurityIncident>> ListByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.Incidents.Where(i => i.UserId == userId).OrderByDescending(i => i.OccurredAtUtc).ToListAsync(ct);

    public void Add(SecurityIncident incident) => _context.Incidents.Add(incident);
}
