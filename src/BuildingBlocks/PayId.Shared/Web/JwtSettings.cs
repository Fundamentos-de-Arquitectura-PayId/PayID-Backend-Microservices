namespace PayId.Shared.Web;

/// <summary>Parámetros JWT. El secreto llega por JwtSettings__Secret; nunca se guarda en el repositorio.</summary>
public sealed class JwtSettings
{
    public const string Section = "JwtSettings";
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "payid-identity";
    public string Audience { get; set; } = "payid-clients";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
