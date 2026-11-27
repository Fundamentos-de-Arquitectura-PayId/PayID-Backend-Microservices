namespace PayId.Shared.Messaging;

/// <summary>Publica eventos de integración desde la capa de aplicación (se guardan en el Outbox).</summary>
public interface IEventPublisher
{
    Task PublishAsync<T>(T @event, CancellationToken ct = default) where T : IntegrationEvent;
}

/// <summary>Transporte físico de mensajes (Kafka o memoria).</summary>
public interface IMessageBus
{
    Task SendAsync(string topic, string key, string payload, CancellationToken ct = default);
}

/// <summary>Manejador de un evento de integración consumido desde Kafka.</summary>
public interface IIntegrationEventHandler<in T> where T : IntegrationEvent
{
    Task HandleAsync(T @event, CancellationToken ct);
}
