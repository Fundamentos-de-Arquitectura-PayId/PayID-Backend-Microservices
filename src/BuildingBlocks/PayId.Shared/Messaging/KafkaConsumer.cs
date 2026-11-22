using System.Text.Json;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PayId.Shared.Messaging;

/// <summary>Registro de suscripciones: tópico → tipo de evento.</summary>
public sealed class EventSubscriptions(IEnumerable<SubscriptionRegistration> registrations)
{
    public Dictionary<string, Type> Topics { get; } = registrations.ToDictionary(r => r.Topic, r => r.EventType);
}

public sealed record SubscriptionRegistration(string Topic, Type EventType);

/// <summary>Consume los tópicos suscritos y delega en los IIntegrationEventHandler registrados.</summary>
public sealed class KafkaConsumerService(
    IServiceScopeFactory scopes,
    EventSubscriptions subscriptions,
    IOptions<KafkaOptions> options,
    ILogger<KafkaConsumerService> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopes = scopes;
    private readonly EventSubscriptions _subscriptions = subscriptions;
    private readonly KafkaOptions _options = options.Value;
    private readonly ILogger _logger = logger;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);

    private async Task ConsumeLoop(CancellationToken ct)
    {
        if (_subscriptions.Topics.Count == 0) return;
        var config = new ConsumerConfig
        {
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            AllowAutoCreateTopics = true,
            // Detecta pronto los tópicos que otro microservicio crea después de la suscripción (por defecto 5 min).
            TopicMetadataRefreshIntervalMs = 15000
        };
        _options.Apply(config);
        await EnsureTopicsAsync();
        using var consumer = new ConsumerBuilder<string, string>(config).Build();
        consumer.Subscribe(_subscriptions.Topics.Keys);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(ct);
                if (result?.Message is null) continue;
                await DispatchAsync(result.Topic, result.Message.Value, ct);
                consumer.Commit(result);
            }
            catch (OperationCanceledException) { break; }
            catch (ConsumeException ex) when (ex.Error.Code == ErrorCode.UnknownTopicOrPart)
            {
                _logger.LogDebug("Tópico aún no disponible: {Reason}", ex.Error.Reason);
                await Task.Delay(1000, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error al consumir un mensaje de Kafka");
                await Task.Delay(1000, ct);
            }
        }
        consumer.Close();
    }

    /// <summary>
    /// Crea los tópicos suscritos si no existen, para no depender de que el productor publique primero.
    /// Es de mejor esfuerzo: si el broker no permite crear tópicos (permisos o Event Hubs), solo registra un aviso.
    /// </summary>
    private async Task EnsureTopicsAsync()
    {
        var adminConfig = new AdminClientConfig();
        _options.Apply(adminConfig);
        try
        {
            using var admin = new AdminClientBuilder(adminConfig).Build();
            await admin.CreateTopicsAsync(_subscriptions.Topics.Keys.Select(t => new TopicSpecification { Name = t, NumPartitions = 1, ReplicationFactor = -1 }));
        }
        catch (CreateTopicsException ex) when (ex.Results.All(r => r.Error.Code is ErrorCode.NoError or ErrorCode.TopicAlreadyExists))
        {
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron crear los tópicos suscritos; se esperará a que existan");
        }
    }

    /// <summary>Deserializa y entrega el evento al manejador. Público para pruebas.</summary>
    public async Task DispatchAsync(string topic, string payload, CancellationToken ct)
    {
        if (!_subscriptions.Topics.TryGetValue(topic, out var type)) return;
        var @event = JsonSerializer.Deserialize(payload, type, MessagingJson.Options);
        if (@event is null) return;
        using var scope = _scopes.CreateScope();
        var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(type);
        foreach (var handler in scope.ServiceProvider.GetServices(handlerType))
        {
            var method = handlerType.GetMethod("HandleAsync")!;
            await (Task)method.Invoke(handler, [@event, ct])!;
        }
    }
}
