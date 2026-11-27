using MediatR;
using PayId.Identity.Application.Ports.Out;
using PayId.Shared.Domain;

namespace PayId.Identity.Application.Auth;

/// <summary>US16: renueva el access token con un refresh token válido (rotación).</summary>
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<AuthTokensDto>;

public sealed class RefreshTokenCommandHandler(
    IUserAccountRepository accounts,
    ITokenService tokens,
    IRefreshTokenStore refreshTokens,
    IClock clock) : IRequestHandler<RefreshTokenCommand, AuthTokensDto>
{
    private readonly IUserAccountRepository _accounts = accounts;
    private readonly ITokenService _tokens = tokens;
    private readonly IRefreshTokenStore _refreshTokens = refreshTokens;
    private readonly IClock _clock = clock;

    public async Task<AuthTokensDto> Handle(RefreshTokenCommand request, CancellationToken ct)
    {
        var userId = await _refreshTokens.FindUserAsync(request.RefreshToken, ct)
            ?? throw new UnauthorizedException("Refresh token inválido o expirado.");
        var account = await _accounts.FindByIdAsync(userId, ct)
            ?? throw new UnauthorizedException("Refresh token inválido o expirado.");
        if (account.IsLockedOut(_clock.UtcNow))
            throw new LockedException("La cuenta está bloqueada temporalmente.", account.LockoutEndUtc!.Value);
        await _refreshTokens.RevokeAsync(request.RefreshToken, ct);
        return await LoginCommandHandler.IssueTokensAsync(account, _tokens, _refreshTokens, ct);
    }
}

/// <summary>US16: cierra la sesión revocando el refresh token.</summary>
public sealed record LogoutCommand(string RefreshToken) : IRequest;

public sealed class LogoutCommandHandler(IRefreshTokenStore refreshTokens) : IRequestHandler<LogoutCommand>
{
    private readonly IRefreshTokenStore _refreshTokens = refreshTokens;

    public Task Handle(LogoutCommand request, CancellationToken ct) => _refreshTokens.RevokeAsync(request.RefreshToken, ct);
}
