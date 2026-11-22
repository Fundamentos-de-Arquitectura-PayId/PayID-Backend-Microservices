namespace PayId.Audit.Domain.Model;

/// <summary>
/// Registro inmutable (append-only) de un evento de integración. No expone operaciones de modificación:
/// la base de datos solo recibe INSERT y SELECT.
/// </summary>
public sealed class AuditEntry
{
    private AuditEntry() { }

    public long Id { get; private set; }
    public Guid EventId { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string Topic { get; private set; } = string.Empty;
    public Guid? UserId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }

    public static AuditEntry Create(Guid eventId, string eventType, string topic, Guid? userId, string payload, DateTime occurredAtUtc, DateTime recordedAtUtc) =>
        new()
        {
            EventId = eventId, EventType = eventType, Topic = topic, UserId = userId, Payload = payload,
            OccurredAtUtc = occurredAtUtc, RecordedAtUtc = recordedAtUtc
        };
}
