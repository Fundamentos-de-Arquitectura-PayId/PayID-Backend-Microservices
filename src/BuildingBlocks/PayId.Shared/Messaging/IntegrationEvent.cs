using System.Text.RegularExpressions;

namespace PayId.Shared.Messaging;

/// <summary>Evento de integración publicado en Kafka entre microservicios.</summary>
public abstract record IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>Convención de nombres de tópicos: payid.&lt;evento-en-kebab-case&gt;.</summary>
public static partial class EventTopics
{
    public static string For<T>() where T : IntegrationEvent => For(typeof(T));

    public static string For(Type eventType) =>
        "payid." + KebabRegex().Replace(eventType.Name, "$1-$2").ToLowerInvariant();

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex KebabRegex();
}
