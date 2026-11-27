using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PayId.Compliance.Domain.Model;
using PayId.Compliance.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Compliance.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Compliance (payid_compliance).</summary>
public sealed class ComplianceDbContext(DbContextOptions<ComplianceDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Consent> Consents => Set<Consent>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Consent>(e =>
        {
            e.ToTable("consents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Version).HasMaxLength(20);
            e.HasIndex(x => new { x.UserId, x.Type }).IsUnique();
        });
        modelBuilder.Entity<ConsentRecord>(e =>
        {
            e.ToTable("consent_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Version).HasMaxLength(20);
            e.Property(x => x.IpAddress).HasMaxLength(45);
            e.HasIndex(x => new { x.UserId, x.RecordedAtUtc });
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ComplianceDbContext>
{
    public ComplianceDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ComplianceDbContext>()
            .UseMySql("Server=localhost;Database=payid_compliance", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}

public sealed class ConsentRepository(ComplianceDbContext context) : IConsentRepository
{
    private readonly ComplianceDbContext _context = context;

    public async Task<IReadOnlyList<Consent>> ListByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.Consents.Where(c => c.UserId == userId).ToListAsync(ct);

    public Task<Consent?> FindAsync(Guid userId, ConsentType type, CancellationToken ct) =>
        _context.Consents.FirstOrDefaultAsync(c => c.UserId == userId && c.Type == type, ct);

    public async Task<IReadOnlyList<ConsentRecord>> HistoryAsync(Guid userId, CancellationToken ct) =>
        await _context.ConsentRecords.Where(r => r.UserId == userId).OrderByDescending(r => r.RecordedAtUtc).ToListAsync(ct);

    public void Add(Consent consent) => _context.Consents.Add(consent);
    public void AddRecord(ConsentRecord record) => _context.ConsentRecords.Add(record);
}
