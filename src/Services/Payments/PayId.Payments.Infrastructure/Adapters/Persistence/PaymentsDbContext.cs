using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using MySqlConnector;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;

namespace PayId.Payments.Infrastructure.Adapters.Persistence;

/// <summary>Base de datos propia del microservicio de Pagos y Billetera (payid_payments).</summary>
public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<TransportCard> TransportCards => Set<TransportCard>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Debt> Debts => Set<Debt>();
    public DbSet<LedgerEntry> Ledger => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Wallet>(e =>
        {
            e.ToTable("wallets");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.UserId).IsUnique();
            e.Property(x => x.Balance).HasPrecision(12, 2);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.Version).IsConcurrencyToken();
        });
        modelBuilder.Entity<TransportCard>(e =>
        {
            e.ToTable("transport_cards");
            e.HasKey(x => x.Id);
            e.Property(x => x.CardNumber).HasMaxLength(20);
            e.Property(x => x.Operator).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Alias).HasMaxLength(60);
            e.Property(x => x.Balance).HasPrecision(12, 2);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.UserId, x.CardNumber }).IsUnique();
        });
        modelBuilder.Entity<Payment>(e =>
        {
            e.ToTable("payments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Method).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.IdempotencyKey).HasMaxLength(80);
            e.Property(x => x.Reference).HasMaxLength(60);
            e.Property(x => x.FailureReason).HasMaxLength(250);
            e.HasIndex(x => new { x.UserId, x.IdempotencyKey }).IsUnique();
        });
        modelBuilder.Entity<Debt>(e =>
        {
            e.ToTable("debts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Creditor).HasMaxLength(80);
            e.Property(x => x.Concept).HasMaxLength(160);
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.HasIndex(x => x.UserId);
        });
        modelBuilder.Entity<LedgerEntry>(e =>
        {
            e.ToTable("ledger_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Account).HasMaxLength(20);
            e.Property(x => x.Type).HasMaxLength(20);
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.BalanceAfter).HasPrecision(12, 2);
            e.Property(x => x.Description).HasMaxLength(200);
            e.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
        });
        modelBuilder.ApplyOutbox();
    }

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("El saldo cambió mientras se procesaba la operación. Intente nuevamente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            throw new ConflictException("La operación ya fue registrada (Idempotency-Key repetida en paralelo).");
        }
    }
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PaymentsDbContext>
{
    public PaymentsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PaymentsDbContext>()
            .UseMySql("Server=localhost;Database=payid_payments", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}
