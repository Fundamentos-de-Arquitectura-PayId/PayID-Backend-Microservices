using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PayId.Audit.Domain.Model;
using PayId.Audit.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Audit.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Auditoría (payid_audit).</summary>
public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    public DbSet<AuditEntry> Entries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditEntry>(e =>
        {
            e.ToTable("audit_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.Property(x => x.EventType).HasMaxLength(80);
            e.Property(x => x.Topic).HasMaxLength(120);
            e.Property(x => x.Payload).HasColumnType("json");
            e.HasIndex(x => x.EventId).IsUnique();
            e.HasIndex(x => new { x.UserId, x.OccurredAtUtc });
            e.HasIndex(x => new { x.EventType, x.OccurredAtUtc });
        });
        modelBuilder.ApplyOutbox();
    }

    /// <summary>Protección adicional: el log no admite modificaciones ni borrados.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (ChangeTracker.Entries<AuditEntry>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("El log de auditoría es inmutable.");
        return base.SaveChangesAsync(cancellationToken);
    }
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AuditDbContext>()
            .UseMySql("Server=localhost;Database=payid_audit", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}

public sealed class AuditRepository(AuditDbContext context) : IAuditRepository
{
    private readonly AuditDbContext _context = context;

    public Task<bool> ExistsAsync(Guid eventId, CancellationToken ct) => _context.Entries.AnyAsync(e => e.EventId == eventId, ct);

    public async Task<(IReadOnlyList<AuditEntry> Items, int Total)> PageAsync(AuditFilter filter, int page, int size, CancellationToken ct)
    {
        var query = _context.Entries.AsNoTracking().AsQueryable();
        if (filter.UserId.HasValue) query = query.Where(e => e.UserId == filter.UserId);
        if (!string.IsNullOrWhiteSpace(filter.EventType)) query = query.Where(e => e.EventType == filter.EventType);
        if (filter.FromUtc.HasValue) query = query.Where(e => e.OccurredAtUtc >= filter.FromUtc);
        if (filter.ToUtc.HasValue) query = query.Where(e => e.OccurredAtUtc <= filter.ToUtc);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public async Task AppendAsync(AuditEntry entry, CancellationToken ct)
    {
        _context.Entries.Add(entry);
        await _context.SaveChangesAsync(ct);
    }
}
