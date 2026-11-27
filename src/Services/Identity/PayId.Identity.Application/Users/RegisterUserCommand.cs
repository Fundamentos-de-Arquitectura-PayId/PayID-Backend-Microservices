using MediatR;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Application.Users;

/// <summary>US1: registro con correo o celular.</summary>
public sealed record RegisterUserCommand(string? Email, string? Phone, string FullName, string? Dni, string Password) : IRequest<UserDto>;

public sealed class RegisterUserCommandHandler(
    IUserAccountRepository accounts,
    IPasswordHasher hasher,
    IEventPublisher events,
    IUnitOfWork unitOfWork,
    IClock clock) : IRequestHandler<RegisterUserCommand, UserDto>
{
    private readonly IUserAccountRepository _accounts = accounts;
    private readonly IPasswordHasher _hasher = hasher;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<UserDto> Handle(RegisterUserCommand request, CancellationToken ct)
    {
        PasswordPolicy.Ensure(request.Password);
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        if (await _accounts.ExistsAsync(email, phone, ct))
            throw new ConflictException("Ya existe una cuenta con ese correo o celular.");

        var account = UserAccount.Register(email, phone, request.FullName, request.Dni, _hasher.Hash(request.Password), _clock.UtcNow);
        _accounts.Add(account);
        await _events.PublishAsync(new UserRegistered(account.Id, account.Email, account.Phone, account.FullName), ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return UserDto.From(account);
    }
}

/// <summary>Política de contraseñas: mínimo 8 caracteres con letras y números.</summary>
public static class PasswordPolicy
{
    public static void Ensure(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new DomainException("La contraseña debe tener al menos 8 caracteres, con letras y números.", "weak_password");
    }
}
