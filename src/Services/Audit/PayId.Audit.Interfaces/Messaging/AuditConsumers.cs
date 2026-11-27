using System.Reflection;
using MediatR;
using PayId.Audit.Application;
using PayId.Shared.Messaging;

namespace PayId.Audit.Interfaces.Messaging;

/// <summary>Consumidor genérico que registra cualquier evento en el log de auditoría.</summary>
public sealed class AuditEventConsumer<TEvent>(ISender sender) : IIntegrationEventHandler<TEvent> where TEvent : IntegrationEvent
{
    private readonly ISender _sender = sender;

    public Task HandleAsync(TEvent @event, CancellationToken ct) => _sender.Send(new RecordAuditEntryCommand(@event), ct);
}

public static class AuditConsumerRegistration
{
    /// <summary>Se suscribe a todos los contratos de eventos publicados por PayID (capítulo IV).</summary>
    public static IServiceCollection AddAuditConsumers(this IServiceCollection services)
    {
        var register = typeof(MessagingExtensions).GetMethod(nameof(MessagingExtensions.AddEventHandler))!;
        var contracts = typeof(IntegrationEvent).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsClass: true } && t.IsSubclassOf(typeof(IntegrationEvent)) && t.Namespace == "PayId.Shared.Messaging.Contracts");
        foreach (var contract in contracts)
            register.MakeGenericMethod(contract, typeof(AuditEventConsumer<>).MakeGenericType(contract)).Invoke(null, [services]);
        return services;
    }
}
