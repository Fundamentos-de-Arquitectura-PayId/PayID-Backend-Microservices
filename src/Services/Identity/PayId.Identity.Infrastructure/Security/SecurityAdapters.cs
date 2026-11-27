using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;
using PayId.Shared.Web;

namespace PayId.Identity.Infrastructure.Security;

/// <summary>Hash de contraseñas con BCrypt (factor 11).</summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}

/// <summary>Emite JWT firmados con HMAC-SHA256; el secreto proviene de JwtSettings__Secret.</summary>
public sealed class JwtTokenService(IOptions<JwtSettings> settings) : ITokenService
{
    private readonly JwtSettings _settings = settings.Value;

    public AccessToken CreateAccessToken(UserAccount account)
    {
        var claims = new List<Claim> { new("sub", account.Id.ToString()), new("name", account.FullName) };
        if (account.Email is not null) claims.Add(new Claim("email", account.Email));
        if (account.Phone is not null) claims.Add(new Claim("phone_number", account.Phone));
        claims.Add(new Claim("identity_verified", account.IdentityVerified ? "true" : "false"));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenMinutes),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
        return new AccessToken(token, _settings.AccessTokenMinutes * 60);
    }

    public string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
        .Replace('+', '-').Replace('/', '_').TrimEnd('=');
}

/// <summary>Refresh tokens en caché distribuida (Redis) con expiración.</summary>
public sealed class DistributedRefreshTokenStore(IDistributedCache cache, IOptions<JwtSettings> settings) : IRefreshTokenStore
{
    private readonly IDistributedCache _cache = cache;
    private readonly JwtSettings _settings = settings.Value;

    private static string Key(string token) =>
        "payid:refresh:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public Task StoreAsync(string token, Guid userId, CancellationToken ct) =>
        _cache.SetStringAsync(Key(token), userId.ToString(),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(_settings.RefreshTokenDays) }, ct);

    public async Task<Guid?> FindUserAsync(string token, CancellationToken ct)
    {
        var value = await _cache.GetStringAsync(Key(token), ct);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    public Task RevokeAsync(string token, CancellationToken ct) => _cache.RemoveAsync(Key(token), ct);
}
