using PayId.Shared.Domain;

namespace PayId.Compliance.Domain.Model;

/// <summary>Tipos de consentimiento exigidos por la Ley 29733 de Protección de Datos Personales.</summary>
public enum ConsentType { TermsAndConditions, PrivacyPolicy, ReniecDataSharing, Marketing }

/// <summary>Estado vigente de un consentimiento del usuario.</summary>
public sealed class Consent : Entity
{
    private Consent() { }

    public Guid UserId { get; private set; }
    public ConsentType Type { get; private set; }
    public bool Granted { get; private set; }
    public string Version { get; private set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Los consentimientos obligatorios no pueden revocarse mientras la cuenta esté activa.</summary>
    public static bool IsMandatory(ConsentType type) => type is ConsentType.TermsAndConditions or ConsentType.PrivacyPolicy;

    public static Consent Record(Guid userId, ConsentType type, bool granted, string version, DateTime nowUtc)
    {
        var consent = new Consent { UserId = userId, Type = type };
        consent.Change(granted, version, nowUtc);
        return consent;
    }

    public void Change(bool granted, string version, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(version)) throw new DomainException("La versión del documento aceptado es obligatoria.", "version_required");
        if (!granted && IsMandatory(Type))
            throw new DomainException("Este consentimiento es obligatorio para usar PayID; para revocarlo debe cerrar su cuenta.", "mandatory_consent");
        Granted = granted;
        Version = version.Trim();
        UpdatedAtUtc = nowUtc;
    }
}

/// <summary>Registro histórico inmutable de cada cambio de consentimiento (trazabilidad).</summary>
public sealed class ConsentRecord : Entity
{
    private ConsentRecord() { }

    public Guid UserId { get; private set; }
    public ConsentType Type { get; private set; }
    public bool Granted { get; private set; }
    public string Version { get; private set; } = string.Empty;
    public string? IpAddress { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }

    public static ConsentRecord From(Consent consent, string? ipAddress) => new()
    {
        UserId = consent.UserId, Type = consent.Type, Granted = consent.Granted, Version = consent.Version,
        IpAddress = ipAddress, RecordedAtUtc = consent.UpdatedAtUtc
    };
}
