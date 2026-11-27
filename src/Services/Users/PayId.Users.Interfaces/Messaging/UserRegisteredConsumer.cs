using MediatR;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;
using PayId.Users.Application.Profiles;

namespace PayId.Users.Interfaces.Messaging;

/// <summary>Crea el perfil del titular cuando Identidad registra una cuenta.</summary>
public sealed class UserRegisteredConsumer(ISender sender) : IIntegrationEventHandler<UserRegistered>
{
    private readonly ISender _sender = sender;

    public Task HandleAsync(UserRegistered @event, CancellationToken ct) =>
        _sender.Send(new CreateUserProfileCommand(@event.UserId, @event.FullName, @event.Email, @event.Phone), ct);
}
