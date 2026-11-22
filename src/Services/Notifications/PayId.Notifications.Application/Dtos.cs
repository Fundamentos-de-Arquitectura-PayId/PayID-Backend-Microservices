using PayId.Notifications.Domain.Model;

namespace PayId.Notifications.Application;

public sealed record NotificationDto(Guid Id, string Category, string Title, string Message, bool IsRead, DateTime CreatedAtUtc, DateTime? ReadAtUtc)
{
    public static NotificationDto From(Notification n) => new(n.Id, n.Category.ToString(), n.Title, n.Message, n.IsRead, n.CreatedAtUtc, n.ReadAtUtc);
}

public sealed record UnreadCountDto(int Unread);
