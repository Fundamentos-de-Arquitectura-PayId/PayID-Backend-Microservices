using PayId.Shared.Domain;

namespace PayId.Security.Domain.Model;

public enum DevicePlatform { Android, iOS, Web }

/// <summary>Dispositivo de confianza del usuario (Sprint 2). Máximo 5 dispositivos activos.</summary>
public sealed class TrustedDevice : Entity
{
    public const int MaxActiveDevices = 5;

    private TrustedDevice() { }

    public Guid UserId { get; private set; }
    public string DeviceId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DevicePlatform Platform { get; private set; }
    public string? PushToken { get; private set; }
    public DateTime RegisteredAtUtc { get; private set; }
    public DateTime LastSeenAtUtc { get; private set; }
    public bool Revoked { get; private set; }

    public static TrustedDevice Register(Guid userId, string deviceId, string name, DevicePlatform platform, string? pushToken, int activeDevices, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(deviceId)) throw new DomainException("El identificador del dispositivo es obligatorio.", "device_id_required");
        if (activeDevices >= MaxActiveDevices)
            throw new DomainException($"Solo se permiten {MaxActiveDevices} dispositivos activos. Revoque uno antes de agregar otro.", "device_limit");
        return new TrustedDevice
        {
            UserId = userId,
            DeviceId = deviceId.Trim(),
            Name = string.IsNullOrWhiteSpace(name) ? "Dispositivo" : name.Trim(),
            Platform = platform,
            PushToken = pushToken,
            RegisteredAtUtc = nowUtc,
            LastSeenAtUtc = nowUtc
        };
    }

    public void Refresh(string name, string? pushToken, DateTime nowUtc)
    {
        if (!string.IsNullOrWhiteSpace(name)) Name = name.Trim();
        PushToken = pushToken ?? PushToken;
        LastSeenAtUtc = nowUtc;
    }

    public void Revoke() => Revoked = true;

    public void EnsureOwnedBy(Guid userId)
    {
        if (UserId != userId) throw new ForbiddenException("El dispositivo pertenece a otro usuario.");
    }
}

/// <summary>Incidente de seguridad registrado a partir de eventos de Identidad.</summary>
public sealed class SecurityIncident : Entity
{
    private SecurityIncident() { }

    public Guid UserId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Detail { get; private set; } = string.Empty;
    public DateTime OccurredAtUtc { get; private set; }
    public Guid SourceEventId { get; private set; }

    public static SecurityIncident Create(Guid userId, string type, string detail, DateTime occurredAtUtc, Guid sourceEventId) =>
        new() { UserId = userId, Type = type, Detail = detail, OccurredAtUtc = occurredAtUtc, SourceEventId = sourceEventId };
}
