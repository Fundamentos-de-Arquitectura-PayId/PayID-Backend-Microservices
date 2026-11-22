using System.Text.RegularExpressions;
using PayId.Shared.Domain;

namespace PayId.Identity.Domain.Model;

/// <summary>Resultado de registrar un intento de inicio de sesión fallido.</summary>
public enum FailedLoginOutcome { Failed, Locked }

/// <summary>
/// Cuenta de usuario (US1, US22). Regla de negocio: tras 5 intentos fallidos la cuenta se bloquea 15 minutos.
/// </summary>
public sealed partial class UserAccount : Entity
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private UserAccount() { }

    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string? Dni { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public int FailedLoginAttempts { get; private set; }
    public DateTime? LockoutEndUtc { get; private set; }
    public bool IdentityVerified { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Crea una cuenta con correo o celular (al menos uno es obligatorio).</summary>
    public static UserAccount Register(string? email, string? phone, string fullName, string? dni, string passwordHash, DateTime nowUtc)
    {
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (email is null && phone is null)
            throw new DomainException("Debe registrar un correo electrónico o un número de celular.", "contact_required");
        if (email is not null && !EmailRegex().IsMatch(email))
            throw new DomainException("El correo electrónico no tiene un formato válido.", "invalid_email");
        if (phone is not null && !PhoneRegex().IsMatch(phone))
            throw new DomainException("El número de celular no tiene un formato válido.", "invalid_phone");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("El nombre completo es obligatorio.", "full_name_required");
        if (dni is not null && !IsValidDni(dni))
            throw new DomainException("El DNI debe tener 8 dígitos.", "invalid_dni");
        return new UserAccount
        {
            Email = email,
            Phone = phone,
            FullName = fullName.Trim(),
            Dni = dni,
            PasswordHash = passwordHash,
            CreatedAtUtc = nowUtc
        };
    }

    public static bool IsValidDni(string dni) => DniRegex().IsMatch(dni);

    public bool IsLockedOut(DateTime nowUtc) => LockoutEndUtc.HasValue && LockoutEndUtc.Value > nowUtc;

    /// <summary>Registra un intento fallido; al quinto intento consecutivo bloquea la cuenta.</summary>
    public FailedLoginOutcome RegisterFailedLogin(DateTime nowUtc)
    {
        if (LockoutEndUtc.HasValue && LockoutEndUtc.Value <= nowUtc)
        {
            // El bloqueo anterior ya venció: se reinicia el contador.
            LockoutEndUtc = null;
            FailedLoginAttempts = 0;
        }
        FailedLoginAttempts++;
        if (FailedLoginAttempts < MaxFailedAttempts) return FailedLoginOutcome.Failed;
        LockoutEndUtc = nowUtc.Add(LockoutDuration);
        return FailedLoginOutcome.Locked;
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginAttempts = 0;
        LockoutEndUtc = null;
    }

    public void MarkIdentityVerified(string dni)
    {
        Dni = dni;
        IdentityVerified = true;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^\+?\d{9,15}$")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"^\d{8}$")]
    private static partial Regex DniRegex();
}
