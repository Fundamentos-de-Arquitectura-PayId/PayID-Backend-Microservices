using Microsoft.EntityFrameworkCore;
using PayId.Documents.Domain.Model;
using PayId.Documents.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Documents.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Documentos (payid_documents).</summary>
public sealed class DocumentsDbContext(DbContextOptions<DocumentsDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Renewal> Renewals => Set<Renewal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(e =>
        {
            e.ToTable("documents");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Number).HasMaxLength(20).IsRequired();
            e.Property(x => x.StatusReason).HasMaxLength(300);
            e.HasIndex(x => new { x.OwnerUserId, x.Type, x.Number });
            e.HasIndex(x => x.ExpiryDate);
            e.HasQueryFilter(x => !x.IsDeleted);
        });
        modelBuilder.Entity<Renewal>(e =>
        {
            e.ToTable("renewals");
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => x.DocumentId);
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}

public sealed class DesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<DocumentsDbContext>
{
    public DocumentsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseMySql("Server=localhost;Database=payid_documents", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}
