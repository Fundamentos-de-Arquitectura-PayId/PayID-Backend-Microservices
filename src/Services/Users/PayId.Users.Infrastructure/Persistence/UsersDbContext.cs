using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PayId.Users.Domain.Model;
using PayId.Users.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Users.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Usuarios (payid_users).</summary>
public sealed class UsersDbContext(DbContextOptions<UsersDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<UserProfile> Profiles => Set<UserProfile>();
    public DbSet<FamilyProfile> FamilyProfiles => Set<FamilyProfile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(e =>
        {
            e.ToTable("user_profiles");
            e.HasKey(x => x.UserId);
            e.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            e.Property(x => x.Email).HasMaxLength(160);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Address).HasMaxLength(250);
            e.Property(x => x.PinHash).HasMaxLength(100);
            e.Ignore(x => x.HasPin);
        });
        modelBuilder.Entity<FamilyProfile>(e =>
        {
            e.ToTable("family_profiles");
            e.HasKey(x => x.Id);
            e.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            e.Property(x => x.Relationship).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Dni).HasMaxLength(8);
            e.HasIndex(x => x.OwnerUserId);
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<UsersDbContext>
{
    public UsersDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<UsersDbContext>()
            .UseMySql("Server=localhost;Database=payid_users", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}
