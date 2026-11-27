using PayId.Shared.Domain;

namespace PayId.Users.Domain.Model;

public enum Relationship { Child, Spouse, Parent, Sibling, Other }

/// <summary>Perfil familiar administrado por el titular (US2). Máximo 5 perfiles por titular.</summary>
public sealed class FamilyProfile : Entity
{
    public const int MaxProfilesPerOwner = 5;

    private FamilyProfile() { }

    public Guid OwnerUserId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public Relationship Relationship { get; private set; }
    public DateOnly BirthDate { get; private set; }
    public string? Dni { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static FamilyProfile Create(Guid ownerUserId, string fullName, Relationship relationship, DateOnly birthDate, string? dni, int currentCount, DateTime nowUtc)
    {
        if (currentCount >= MaxProfilesPerOwner)
            throw new DomainException($"Solo se permiten {MaxProfilesPerOwner} perfiles familiares.", "profile_limit");
        var profile = new FamilyProfile { OwnerUserId = ownerUserId, CreatedAtUtc = nowUtc };
        profile.Update(fullName, relationship, birthDate, dni, nowUtc);
        return profile;
    }

    public void Update(string fullName, Relationship relationship, DateOnly birthDate, string? dni, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new DomainException("El nombre es obligatorio.", "full_name_required");
        if (birthDate > DateOnly.FromDateTime(nowUtc)) throw new DomainException("La fecha de nacimiento no puede ser futura.", "invalid_birth_date");
        if (dni is not null && (dni.Length != 8 || !dni.All(char.IsDigit))) throw new DomainException("El DNI debe tener 8 dígitos.", "invalid_dni");
        FullName = fullName.Trim();
        Relationship = relationship;
        BirthDate = birthDate;
        Dni = dni;
    }

    public void EnsureOwnedBy(Guid userId)
    {
        if (OwnerUserId != userId) throw new ForbiddenException("El perfil pertenece a otro titular.");
    }
}
