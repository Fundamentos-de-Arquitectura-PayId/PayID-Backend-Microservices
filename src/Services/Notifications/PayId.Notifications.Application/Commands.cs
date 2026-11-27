using MediatR;
using PayId.Notifications.Domain.Model;
using PayId.Notifications.Domain.Repositories;
using PayId.Shared.Application;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;

namespace PayId.Notifications.Application;

/// <summary>US10 / US21: crea la notificación correspondiente a un evento (idempotente por EventId) y la envía por push.</summary>
public sealed record CreateNotificationFromEventCommand(IntegrationEvent Event) : IRequest<bool>;

public sealed class CreateNotificationFromEventCommandHandler(INotificationRepository notifications, IPushSender push, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<CreateNotificationFromEventCommand, bool>
{
    private readonly INotificationRepository _notifications = notifications;
    private readonly IPushSender _push = push;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<bool> Handle(CreateNotificationFromEventCommand request, CancellationToken ct)
    {
        var content = NotificationTemplates.From(request.Event);
        if (content is null || await _notifications.ExistsForEventAsync(request.Event.EventId, ct)) return false;
        var notification = Notification.Create(content.UserId, content.Category, content.Title, content.Message, request.Event.EventId, _clock.UtcNow);
        _notifications.Add(notification);
        await _unitOfWork.SaveChangesAsync(ct);
        await _push.SendAsync(notification, ct);
        return true;
    }
}

/// <summary>US21: marca una notificación como leída.</summary>
public sealed record MarkNotificationReadCommand(Guid NotificationId, Guid RequesterId) : IRequest;

public sealed class MarkNotificationReadCommandHandler(INotificationRepository notifications, IUnitOfWork unitOfWork, IClock clock) : IRequestHandler<MarkNotificationReadCommand>
{
    private readonly INotificationRepository _notifications = notifications;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task Handle(MarkNotificationReadCommand request, CancellationToken ct)
    {
        var notification = await _notifications.FindAsync(request.NotificationId, ct) ?? throw new NotFoundException("La notificación no existe.");
        notification.EnsureOwnedBy(request.RequesterId);
        notification.MarkRead(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}

/// <summary>US21: bandeja paginada, más recientes primero.</summary>
public sealed record ListNotificationsQuery(Guid UserId, bool UnreadOnly, int Page, int Size) : IRequest<PagedResult<NotificationDto>>;

public sealed class ListNotificationsQueryHandler(INotificationRepository notifications) : IRequestHandler<ListNotificationsQuery, PagedResult<NotificationDto>>
{
    private readonly INotificationRepository _notifications = notifications;

    public async Task<PagedResult<NotificationDto>> Handle(ListNotificationsQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Size, 1, 100);
        var (items, total) = await _notifications.PageAsync(request.UserId, request.UnreadOnly, page, size, ct);
        return new PagedResult<NotificationDto>(items.Select(NotificationDto.From).ToList(), page, size, total);
    }
}

public sealed record CountUnreadQuery(Guid UserId) : IRequest<UnreadCountDto>;

public sealed class CountUnreadQueryHandler(INotificationRepository notifications) : IRequestHandler<CountUnreadQuery, UnreadCountDto>
{
    private readonly INotificationRepository _notifications = notifications;

    public async Task<UnreadCountDto> Handle(CountUnreadQuery request, CancellationToken ct) =>
        new(await _notifications.CountUnreadAsync(request.UserId, ct));
}
