using System.Text.Json;
using MediatR;
using PayId.Audit.Domain.Model;
using PayId.Audit.Domain.Repositories;
using PayId.Shared.Application;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;

namespace PayId.Audit.Application;

public sealed record AuditEntryDto(Guid EventId, string EventType, string Topic, Guid? UserId, JsonElement Payload, DateTime OccurredAtUtc, DateTime RecordedAtUtc)
{
    public static AuditEntryDto From(AuditEntry e) =>
        new(e.EventId, e.EventType, e.Topic, e.UserId, JsonDocument.Parse(e.Payload).RootElement.Clone(), e.OccurredAtUtc, e.RecordedAtUtc);
}

/// <summary>Registra un evento en el log de auditoría (idempotente por EventId).</summary>
public sealed record RecordAuditEntryCommand(IntegrationEvent Event) : IRequest<bool>;

public sealed class RecordAuditEntryCommandHandler(IAuditRepository audit, IClock clock) : IRequestHandler<RecordAuditEntryCommand, bool>
{
    private readonly IAuditRepository _audit = audit;
    private readonly IClock _clock = clock;

    public async Task<bool> Handle(RecordAuditEntryCommand request, CancellationToken ct)
    {
        var @event = request.Event;
        if (await _audit.ExistsAsync(@event.EventId, ct)) return false;
        var type = @event.GetType();
        var payload = JsonSerializer.Serialize(@event, type, MessagingJson.Options);
        await _audit.AppendAsync(AuditEntry.Create(@event.EventId, type.Name, EventTopics.For(type), ExtractUserId(@event), payload,
            @event.OccurredAtUtc, _clock.UtcNow), ct);
        return true;
    }

    /// <summary>Los contratos identifican al usuario con UserId u OwnerUserId.</summary>
    public static Guid? ExtractUserId(IntegrationEvent @event)
    {
        var property = @event.GetType().GetProperty("UserId") ?? @event.GetType().GetProperty("OwnerUserId");
        return property?.GetValue(@event) as Guid?;
    }
}

/// <summary>
/// Consulta del log. Un auditor (rol "auditor") puede filtrar por cualquier usuario;
/// el resto de usuarios solo ve sus propios eventos.
/// </summary>
public sealed record SearchAuditEntriesQuery(Guid RequesterId, bool IsAuditor, Guid? UserId, string? EventType, DateTime? FromUtc, DateTime? ToUtc, int Page, int Size)
    : IRequest<PagedResult<AuditEntryDto>>;

public sealed class SearchAuditEntriesQueryHandler(IAuditRepository audit) : IRequestHandler<SearchAuditEntriesQuery, PagedResult<AuditEntryDto>>
{
    private readonly IAuditRepository _audit = audit;

    public async Task<PagedResult<AuditEntryDto>> Handle(SearchAuditEntriesQuery request, CancellationToken ct)
    {
        if (!request.IsAuditor && request.UserId.HasValue && request.UserId != request.RequesterId)
            throw new ForbiddenException("Solo un auditor puede consultar eventos de otros usuarios.");
        var userId = request.IsAuditor ? request.UserId : request.RequesterId;
        var page = Math.Max(1, request.Page);
        var size = Math.Clamp(request.Size, 1, 200);
        var (items, total) = await _audit.PageAsync(new AuditFilter(userId, request.EventType, request.FromUtc, request.ToUtc), page, size, ct);
        return new PagedResult<AuditEntryDto>(items.Select(AuditEntryDto.From).ToList(), page, size, total);
    }
}
