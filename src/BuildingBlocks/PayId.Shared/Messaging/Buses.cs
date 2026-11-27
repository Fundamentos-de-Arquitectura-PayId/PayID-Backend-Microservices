using System.Collections.Concurrent;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace PayId.Shared.Messaging;

/// <summary>Configuración de Kafka (local) o Azure Event Hubs con interfaz Kafka.</summary>
public sealed class KafkaOptions
{
    public const string Section = "Kafka";
    public string BootstrapServers { get; set; } = "localhost:9092";
    public string? SecurityProtocol { get; set; }
    public string? SaslMechanism { get; set; }
    public string? SaslUsername { get; set; }
    public string? SaslPassword { get; set; }
    public string GroupId { get; set; } = "payid";

    public void Apply(ClientConfig config)
    {
        config.BootstrapServers = BootstrapServers;
        if (!string.IsNullOrWhiteSpace(SecurityProtocol))
            config.SecurityProtocol = Enum.Parse<SecurityProtocol>(SecurityProtocol, true);
        if (!string.IsNullOrWhiteSpace(SaslMechanism))
            config.SaslMechanism = Enum.Parse<SaslMechanism>(SaslMechanism, true);
        config.SaslUsername = SaslUsername;
        config.SaslPassword = SaslPassword;
    }
}

public sealed class KafkaMessageBus : IMessageBus, IDisposable
{
    private readonly IProducer<string, string> _producer;

    public KafkaMessageBus(IOptions<KafkaOptions> options)
    {
        var config = new ProducerConfig { Acks = Acks.All, EnableIdempotence = true };
        options.Value.Apply(config);
        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public async Task SendAsync(string topic, string key, string payload, CancellationToken ct = default) =>
        await _producer.ProduceAsync(topic, new Message<string, string> { Key = key, Value = payload }, ct);

    public void Dispose() => _producer.Dispose();
}

/// <summary>Bus en memoria para pruebas y ejecución sin Kafka.</summary>
public sealed class InMemoryMessageBus : IMessageBus
{
    public ConcurrentQueue<(string Topic, string Key, string Payload)> Sent { get; } = new();

    public Task SendAsync(string topic, string key, string payload, CancellationToken ct = default)
    {
        Sent.Enqueue((topic, key, payload));
        return Task.CompletedTask;
    }
}
