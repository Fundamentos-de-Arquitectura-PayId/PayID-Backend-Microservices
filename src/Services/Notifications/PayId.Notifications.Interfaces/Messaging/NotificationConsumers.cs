using MediatR;
using PayId.Notifications.Application;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Notifications.Interfaces.Messaging;

/// <summary>Consumidor genérico: cualquier evento suscrito se convierte en notificación.</summary>
public sealed class NotificationEventConsumer<TEvent>(ISender sender) : IIntegrationEventHandler<TEvent> where TEvent : IntegrationEvent
{
    private readonly ISender _sender = sender;

    public Task HandleAsync(TEvent @event, CancellationToken ct) => _sender.Send(new CreateNotificationFromEventCommand(@event), ct);
}

public static class NotificationConsumerRegistration
{
    /// <summary>Eventos que generan notificaciones (US9, US10, US21 y seguridad).</summary>
    public static IServiceCollection AddNotificationConsumers(this IServiceCollection services) => services
        .AddEventHandler<DocumentExpiring, NotificationEventConsumer<DocumentExpiring>>()
        .AddEventHandler<DocumentExpired, NotificationEventConsumer<DocumentExpired>>()
        .AddEventHandler<RenewalStatusChanged, NotificationEventConsumer<RenewalStatusChanged>>()
        .AddEventHandler<PaymentCompleted, NotificationEventConsumer<PaymentCompleted>>()
        .AddEventHandler<PaymentRejected, NotificationEventConsumer<PaymentRejected>>()
        .AddEventHandler<IdentityValidated, NotificationEventConsumer<IdentityValidated>>()
        .AddEventHandler<IdentityValidationRejected, NotificationEventConsumer<IdentityValidationRejected>>()
        .AddEventHandler<AccountLocked, NotificationEventConsumer<AccountLocked>>();
}
