using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PayId.Shared.Messaging;

/// <summary>Mensaje pendiente de publicar (patrón Transactional Outbox).</summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

public static class OutboxModelBuilderExtensions
{
    /// <summary>Agrega la tabla outbox_messages al modelo del servicio.</summary>
    public static ModelBuilder ApplyOutbox(this ModelBuilder builder)
    {
        builder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("outbox_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Topic).HasMaxLength(200);
            e.Property(x => x.EventType).HasMaxLength(200);
            e.Property(x => x.Payload).HasColumnType("longtext");
            e.HasIndex(x => x.ProcessedAtUtc);
        });
        return builder;
    }
}

/// <summary>Guarda el evento en el Outbox dentro del mismo DbContext; se confirma con SaveChanges.</summary>
public sealed class OutboxEventPublisher<TContext>(TContext context) : IEventPublisher where TContext : DbContext
{
    private readonly TContext _context = context;

    public Task PublishAsync<T>(T @event, CancellationToken ct = default) where T : IntegrationEvent
    {
        _context.Set<OutboxMessage>().Add(new OutboxMessage
        {
            Id = @event.EventId,
            Topic = EventTopics.For<T>(),
            EventType = typeof(T).Name,
            Payload = JsonSerializer.Serialize(@event, MessagingJson.Options),
            OccurredAtUtc = @event.OccurredAtUtc
        });
        return Task.CompletedTask;
    }
}

/// <summary>Envía periódicamente al bus los mensajes pendientes del Outbox.</summary>
public sealed class OutboxDispatcher<TContext>(IServiceScopeFactory scopes, ILogger<OutboxDispatcher<TContext>> logger)
    : BackgroundService where TContext : DbContext
{
    private readonly IServiceScopeFactory _scopes = scopes;
    private readonly ILogger _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "No se pudo despachar el outbox");
            }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    /// <summary>Despacha hasta 50 mensajes pendientes y devuelve cuántos se enviaron.</summary>
    public async Task<int> DispatchPendingAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
        var pending = await db.Set<OutboxMessage>()
            .Where(m => m.ProcessedAtUtc == null && m.Attempts < 10)
            .OrderBy(m => m.OccurredAtUtc).Take(50).ToListAsync(ct);
        foreach (var message in pending)
        {
            try
            {
                await bus.SendAsync(message.Topic, message.Id.ToString(), message.Payload, ct);
                message.ProcessedAtUtc = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                message.Attempts++;
                message.LastError = ex.Message;
            }
        }
        await db.SaveChangesAsync(ct);
        return pending.Count(m => m.ProcessedAtUtc != null);
    }
}

public static class MessagingJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}
