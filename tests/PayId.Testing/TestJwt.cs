using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace PayId.Testing;

/// <summary>Genera tokens de prueba firmados con el secreto exclusivo de pruebas.</summary>
public static class TestJwt
{
    public const string Secret = "payid-test-secret-only-for-automated-tests-0123456789";
    public const string Issuer = "payid-identity";
    public const string Audience = "payid-clients";

    public static string For(Guid userId, string? role = null)
    {
        var claims = new List<Claim> { new("sub", userId.ToString()) };
        if (role is not null) claims.Add(new Claim("role", role));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret));
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = Issuer,
            Audience = Audience,
            Expires = DateTime.UtcNow.AddMinutes(30),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
    }
}
