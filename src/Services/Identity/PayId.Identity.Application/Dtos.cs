using PayId.Identity.Domain.Model;

namespace PayId.Identity.Application;

/// <summary>Datos públicos de una cuenta.</summary>
public sealed record UserDto(Guid Id, string? Email, string? Phone, string FullName, bool IdentityVerified, DateTime CreatedAtUtc)
{
    public static UserDto From(UserAccount a) => new(a.Id, a.Email, a.Phone, a.FullName, a.IdentityVerified, a.CreatedAtUtc);
}

/// <summary>Tokens emitidos al iniciar sesión o refrescar.</summary>
public sealed record AuthTokensDto(string AccessToken, string RefreshToken, int ExpiresIn, string TokenType, Guid UserId);

/// <summary>Estado de una validación de identidad.</summary>
public sealed record IdentityValidationDto(Guid Id, Guid UserId, string Dni, Guid? DocumentId, string Status, string? Reason, DateTime RequestedAtUtc, DateTime? ResolvedAtUtc)
{
    public static IdentityValidationDto From(IdentityValidation v) =>
        new(v.Id, v.UserId, v.Dni, v.DocumentId, v.Status.ToString(), v.Reason, v.RequestedAtUtc, v.ResolvedAtUtc);
}
