using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PayId.Academic.Domain.Model;
using PayId.Academic.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Academic.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio Académico (payid_academic).</summary>
public sealed class AcademicDbContext(DbContextOptions<AcademicDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<AcademicCredential> Credentials => Set<AcademicCredential>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AcademicCredential>(e =>
        {
            e.ToTable("academic_credentials");
            e.HasKey(x => x.Id);
            e.Property(x => x.University).HasMaxLength(160);
            e.Property(x => x.DegreeName).HasMaxLength(200);
            e.Property(x => x.DegreeType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.DiplomaCode).HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.StatusReason).HasMaxLength(250);
            e.HasIndex(x => new { x.UserId, x.DiplomaCode }).IsUnique();
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AcademicDbContext>
{
    public AcademicDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AcademicDbContext>()
            .UseMySql("Server=localhost;Database=payid_academic", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}

public sealed class CredentialRepository(AcademicDbContext context) : ICredentialRepository
{
    private readonly AcademicDbContext _context = context;

    public Task<AcademicCredential?> FindAsync(Guid id, CancellationToken ct) => _context.Credentials.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<AcademicCredential>> ListByUserAsync(Guid userId, CancellationToken ct) =>
        await _context.Credentials.Where(c => c.UserId == userId).OrderByDescending(c => c.RequestedAtUtc).ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid userId, string diplomaCode, CancellationToken ct) =>
        _context.Credentials.AnyAsync(c => c.UserId == userId && c.DiplomaCode == diplomaCode, ct);

    public void Add(AcademicCredential credential) => _context.Credentials.Add(credential);
}
