using PayId.Shared.Domain;

namespace PayId.Notifications.Domain.Model;

public enum NotificationCategory { Document, Procedure, Payment, Identity, Security }

/// <summary>Notificación del centro de notificaciones (US21). Se genera a partir de eventos de otros servicios.</summary>
public sealed class Notification : Entity
{
    private Notification() { }

    public Guid UserId { get; private set; }
    public NotificationCategory Category { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public Guid SourceEventId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }

    public bool IsRead => ReadAtUtc.HasValue;

    public static Notification Create(Guid userId, NotificationCategory category, string title, string message, Guid sourceEventId, DateTime nowUtc) =>
        new() { UserId = userId, Category = category, Title = title, Message = message, SourceEventId = sourceEventId, CreatedAtUtc = nowUtc };

    public void MarkRead(DateTime nowUtc) => ReadAtUtc ??= nowUtc;

    public void EnsureOwnedBy(Guid userId)
    {
        if (UserId != userId) throw new ForbiddenException("La notificación pertenece a otro usuario.");
    }
}
