using MediatR;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Application.Auth;

/// <summary>US22 / US16: inicio de sesión con correo o celular y contraseña.</summary>
public sealed record LoginCommand(string Identifier, string Password) : IRequest<AuthTokensDto>;

public sealed class LoginCommandHandler(
    IUserAccountRepository accounts,
    IPasswordHasher hasher,
    ITokenService tokens,
    IRefreshTokenStore refreshTokens,
    IEventPublisher events,
    IUnitOfWork unitOfWork,
    IClock clock) : IRequestHandler<LoginCommand, AuthTokensDto>
{
    private const string InvalidCredentials = "Credenciales inválidas.";
    private readonly IUserAccountRepository _accounts = accounts;
    private readonly IPasswordHasher _hasher = hasher;
    private readonly ITokenService _tokens = tokens;
    private readonly IRefreshTokenStore _refreshTokens = refreshTokens;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<AuthTokensDto> Handle(LoginCommand request, CancellationToken ct)
    {
        var account = await _accounts.FindByIdentifierAsync(request.Identifier.Trim(), ct)
            ?? throw new UnauthorizedException(InvalidCredentials);
        var now = _clock.UtcNow;
        if (account.IsLockedOut(now))
            throw new LockedException("La cuenta está bloqueada temporalmente por intentos fallidos.", account.LockoutEndUtc!.Value);

        if (!_hasher.Verify(request.Password, account.PasswordHash))
        {
            var outcome = account.RegisterFailedLogin(now);
            await _events.PublishAsync(new LoginFailed(account.Id, account.FailedLoginAttempts), ct);
            if (outcome == FailedLoginOutcome.Locked)
                await _events.PublishAsync(new AccountLocked(account.Id, account.LockoutEndUtc!.Value), ct);
            await _unitOfWork.SaveChangesAsync(ct);
            if (outcome == FailedLoginOutcome.Locked)
                throw new LockedException("La cuenta fue bloqueada por 15 minutos tras 5 intentos fallidos.", account.LockoutEndUtc!.Value);
            throw new UnauthorizedException(InvalidCredentials);
        }

        account.RegisterSuccessfulLogin();
        await _unitOfWork.SaveChangesAsync(ct);
        return await IssueTokensAsync(account, _tokens, _refreshTokens, ct);
    }

    internal static async Task<AuthTokensDto> IssueTokensAsync(UserAccount account, ITokenService tokens, IRefreshTokenStore store, CancellationToken ct)
    {
        var access = tokens.CreateAccessToken(account);
        var refresh = tokens.CreateRefreshToken();
        await store.StoreAsync(refresh, account.Id, ct);
        return new AuthTokensDto(access.Token, refresh, access.ExpiresInSeconds, "Bearer", account.Id);
    }
}
