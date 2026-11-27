using System.ComponentModel.DataAnnotations;

namespace PayId.Identity.Interfaces.Resources;

/// <summary>Datos para crear una cuenta (US1). Se requiere correo o celular.</summary>
public sealed class RegisterUserRequest
{
    /// <summary>Correo electrónico.</summary>
    /// <example>ana.torres@example.com</example>
    [EmailAddress, MaxLength(160)]
    public string? Email { get; init; }

    /// <summary>Celular en formato internacional o nacional.</summary>
    /// <example>+51987654321</example>
    [MaxLength(20)]
    public string? Phone { get; init; }

    /// <summary>Nombre completo.</summary>
    /// <example>Ana Torres Quispe</example>
    [Required, MaxLength(160)]
    public string FullName { get; init; } = string.Empty;

    /// <summary>DNI (opcional en el registro; se valida con RENIEC al registrar el documento).</summary>
    /// <example>45678912</example>
    [RegularExpression(@"^\d{8}$")]
    public string? Dni { get; init; }

    /// <summary>Contraseña: mínimo 8 caracteres con letras y números.</summary>
    /// <example>Segura2025</example>
    [Required, MinLength(8)]
    public string Password { get; init; } = string.Empty;
}

/// <summary>Credenciales de inicio de sesión (US22).</summary>
public sealed class LoginRequest
{
    /// <summary>Correo o celular registrado.</summary>
    /// <example>ana.torres@example.com</example>
    [Required]
    public string Identifier { get; init; } = string.Empty;

    /// <summary>Contraseña.</summary>
    /// <example>Segura2025</example>
    [Required]
    public string Password { get; init; } = string.Empty;
}

/// <summary>Refresh token emitido en el inicio de sesión.</summary>
public sealed class RefreshTokenRequest
{
    /// <summary>Refresh token opaco.</summary>
    /// <example>3q2-7wEAAAAAa1b2c3d4e5f6g7h8i9j0kLmNoPqRsTuVwXyZ</example>
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}

/// <summary>Solicitud de validación de identidad (US3).</summary>
public sealed class IdentityValidationRequest
{
    /// <summary>DNI de 8 dígitos.</summary>
    /// <example>45678912</example>
    [Required, RegularExpression(@"^\d{8}$")]
    public string Dni { get; init; } = string.Empty;

    /// <summary>Documento registrado asociado (opcional).</summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid? DocumentId { get; init; }
}
