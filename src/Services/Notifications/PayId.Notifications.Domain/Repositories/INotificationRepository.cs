using PayId.Notifications.Domain.Model;

namespace PayId.Notifications.Domain.Repositories;

public interface INotificationRepository
{
    Task<Notification?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsForEventAsync(Guid sourceEventId, CancellationToken ct);
    Task<(IReadOnlyList<Notification> Items, int Total)> PageAsync(Guid userId, bool unreadOnly, int page, int size, CancellationToken ct);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct);
    void Add(Notification notification);
}

/// <summary>Canal de entrega push (FCM/APNs). Implementación actual: registro en log.</summary>
public interface IPushSender
{
    Task SendAsync(Notification notification, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
