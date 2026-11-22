using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PayId.Security.Domain.Model;
using PayId.Security.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Security.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Seguridad (payid_security).</summary>
public sealed class SecurityDbContext(DbContextOptions<SecurityDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<TrustedDevice> Devices => Set<TrustedDevice>();
    public DbSet<SecurityIncident> Incidents => Set<SecurityIncident>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrustedDevice>(e =>
        {
            e.ToTable("trusted_devices");
            e.HasKey(x => x.Id);
            e.Property(x => x.DeviceId).HasMaxLength(120).IsRequired();
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Platform).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.PushToken).HasMaxLength(300);
            e.HasIndex(x => new { x.UserId, x.DeviceId });
        });
        modelBuilder.Entity<SecurityIncident>(e =>
        {
            e.ToTable("security_incidents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasMaxLength(40);
            e.Property(x => x.Detail).HasMaxLength(300);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.SourceEventId).IsUnique();
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SecurityDbContext>
{
    public SecurityDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SecurityDbContext>()
            .UseMySql("Server=localhost;Database=payid_security", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}
