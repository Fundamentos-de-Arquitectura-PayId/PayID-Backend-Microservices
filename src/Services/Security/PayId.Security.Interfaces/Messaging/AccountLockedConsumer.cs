using MediatR;
using PayId.Security.Application.Incidents;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Security.Interfaces.Messaging;

/// <summary>US22: registra un incidente cuando Identidad bloquea una cuenta por intentos fallidos.</summary>
public sealed class AccountLockedConsumer(ISender sender) : IIntegrationEventHandler<AccountLocked>
{
    private readonly ISender _sender = sender;

    public Task HandleAsync(AccountLocked @event, CancellationToken ct) =>
        _sender.Send(new RecordIncidentCommand(@event.UserId, "AccountLocked",
            $"Cuenta bloqueada por intentos fallidos hasta {@event.LockoutEndUtc:yyyy-MM-dd HH:mm} UTC.", @event.OccurredAtUtc, @event.EventId), ct);
}
