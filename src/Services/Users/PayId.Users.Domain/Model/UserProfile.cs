using System.Text.RegularExpressions;
using PayId.Shared.Domain;

namespace PayId.Users.Domain.Model;

/// <summary>Perfil del titular (datos personales y PIN transaccional). Se crea al consumir UserRegistered.</summary>
public sealed partial class UserProfile
{
    private UserProfile() { }

    public Guid UserId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Address { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public string? PinHash { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public bool HasPin => PinHash is not null;

    public static UserProfile Create(Guid userId, string fullName, string? email, string? phone, DateTime nowUtc) =>
        new() { UserId = userId, FullName = fullName, Email = email, Phone = phone, UpdatedAtUtc = nowUtc };

    public void Update(string fullName, string? phone, string? address, DateOnly? birthDate, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new DomainException("El nombre completo es obligatorio.", "full_name_required");
        if (birthDate.HasValue && birthDate.Value > DateOnly.FromDateTime(nowUtc))
            throw new DomainException("La fecha de nacimiento no puede ser futura.", "invalid_birth_date");
        FullName = fullName.Trim();
        Phone = phone;
        Address = address;
        BirthDate = birthDate;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>El PIN tiene entre 4 y 6 dígitos y no puede ser trivial (todos iguales o consecutivos).</summary>
    public static void EnsureValidPin(string pin)
    {
        if (!PinRegex().IsMatch(pin)) throw new DomainException("El PIN debe tener entre 4 y 6 dígitos.", "invalid_pin");
        if (pin.Distinct().Count() == 1 || "0123456789".Contains(pin) || "9876543210".Contains(pin))
            throw new DomainException("El PIN es demasiado predecible.", "weak_pin");
    }

    public void SetPinHash(string pinHash, DateTime nowUtc)
    {
        PinHash = pinHash;
        UpdatedAtUtc = nowUtc;
    }

    [GeneratedRegex(@"^\d{4,6}$")]
    private static partial Regex PinRegex();
}
