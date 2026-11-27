using MediatR;
using PayId.Payments.Application.UseCases;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Interfaces.Messaging;

/// <summary>Abre la billetera del usuario recién registrado.</summary>
public sealed class UserRegisteredConsumer(ISender sender) : IIntegrationEventHandler<UserRegistered>
{
    private readonly ISender _sender = sender;

    public Task HandleAsync(UserRegistered @event, CancellationToken ct) => _sender.Send(new OpenWalletCommand(@event.UserId), ct);
}
