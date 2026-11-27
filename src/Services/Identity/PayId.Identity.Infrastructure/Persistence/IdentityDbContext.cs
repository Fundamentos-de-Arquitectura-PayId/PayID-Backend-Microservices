using Microsoft.EntityFrameworkCore;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;
using PayId.Shared.Messaging;

namespace PayId.Identity.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Identidad (payid_identity).</summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<IdentityValidation> Validations => Set<IdentityValidation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccount>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(160);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            e.Property(x => x.Dni).HasMaxLength(8);
            e.Property(x => x.PasswordHash).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Phone).IsUnique();
        });
        modelBuilder.Entity<IdentityValidation>(e =>
        {
            e.ToTable("identity_validations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Dni).HasMaxLength(8).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Reason).HasMaxLength(300);
            e.HasIndex(x => x.DocumentId);
            e.HasIndex(x => new { x.Status, x.RequestedAtUtc });
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}
