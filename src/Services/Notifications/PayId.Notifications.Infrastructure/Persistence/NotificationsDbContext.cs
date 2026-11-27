using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Logging;
using PayId.Notifications.Domain.Model;
using PayId.Notifications.Domain.Repositories;
using PayId.Shared.Messaging;

namespace PayId.Notifications.Infrastructure.Persistence;

/// <summary>Base de datos propia del microservicio de Notificaciones (payid_notifications).</summary>
public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Title).HasMaxLength(120);
            e.Property(x => x.Message).HasMaxLength(500);
            e.Ignore(x => x.IsRead);
            e.HasIndex(x => x.SourceEventId).IsUnique();
            e.HasIndex(x => new { x.UserId, x.CreatedAtUtc });
        });
        modelBuilder.ApplyOutbox();
    }

    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);
}

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseMySql("Server=localhost;Database=payid_notifications", new MySqlServerVersion(new Version(8, 0, 36))).Options);
}

public sealed class NotificationRepository(NotificationsDbContext context) : INotificationRepository
{
    private readonly NotificationsDbContext _context = context;

    public Task<Notification?> FindAsync(Guid id, CancellationToken ct) => _context.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);

    public Task<bool> ExistsForEventAsync(Guid sourceEventId, CancellationToken ct) => _context.Notifications.AnyAsync(n => n.SourceEventId == sourceEventId, ct);

    public async Task<(IReadOnlyList<Notification> Items, int Total)> PageAsync(Guid userId, bool unreadOnly, int page, int size, CancellationToken ct)
    {
        var query = _context.Notifications.Where(n => n.UserId == userId && (!unreadOnly || n.ReadAtUtc == null));
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(n => n.CreatedAtUtc).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return (items, total);
    }

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct) => _context.Notifications.CountAsync(n => n.UserId == userId && n.ReadAtUtc == null, ct);

    public void Add(Notification notification) => _context.Notifications.Add(notification);
}

/// <summary>Adaptador push provisional: registra el envío. TODO: integrar Firebase Cloud Messaging (ver EVIDENCE_PENDING.md).</summary>
public sealed class LoggingPushSender(ILogger<LoggingPushSender> logger) : IPushSender
{
    private readonly ILogger _logger = logger;

    public Task SendAsync(Notification notification, CancellationToken ct)
    {
        _logger.LogInformation("Push simulado a {UserId}: {Title}", notification.UserId, notification.Title);
        return Task.CompletedTask;
    }
}
