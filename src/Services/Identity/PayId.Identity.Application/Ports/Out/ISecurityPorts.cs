using PayId.Identity.Domain.Model;

namespace PayId.Identity.Application.Ports.Out;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public sealed record AccessToken(string Token, int ExpiresInSeconds);

public interface ITokenService
{
    AccessToken CreateAccessToken(UserAccount account);
    string CreateRefreshToken();
}

/// <summary>Almacén de refresh tokens (Redis en producción).</summary>
public interface IRefreshTokenStore
{
    Task StoreAsync(string token, Guid userId, CancellationToken ct);
    Task<Guid?> FindUserAsync(string token, CancellationToken ct);
    Task RevokeAsync(string token, CancellationToken ct);
}
