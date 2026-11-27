using System.ComponentModel.DataAnnotations;
using PayId.Security.Domain.Model;

namespace PayId.Security.Interfaces.Resources;

/// <summary>Registro de dispositivo de confianza.</summary>
public sealed class RegisterDeviceRequest
{
    /// <summary>Identificador único del dispositivo generado por la app.</summary>
    /// <example>a3f1c9e2-pixel7</example>
    [Required, MaxLength(120)]
    public string DeviceId { get; init; } = string.Empty;

    /// <summary>Nombre visible.</summary>
    /// <example>Pixel 7 de Ana</example>
    [MaxLength(80)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Plataforma: Android, iOS o Web.</summary>
    /// <example>Android</example>
    [Required]
    public DevicePlatform Platform { get; init; }

    /// <summary>Token de notificaciones push (opcional).</summary>
    /// <example>fcm:dX3k...</example>
    [MaxLength(300)]
    public string? PushToken { get; init; }
}
