using PayId.Users.Domain.Model;

namespace PayId.Users.Application;

public sealed record UserProfileDto(Guid UserId, string FullName, string? Email, string? Phone, string? Address, DateOnly? BirthDate, bool HasPin, DateTime UpdatedAtUtc)
{
    public static UserProfileDto From(UserProfile p) => new(p.UserId, p.FullName, p.Email, p.Phone, p.Address, p.BirthDate, p.HasPin, p.UpdatedAtUtc);
}

public sealed record FamilyProfileDto(Guid Id, Guid OwnerUserId, string FullName, string Relationship, DateOnly BirthDate, string? Dni, DateTime CreatedAtUtc)
{
    public static FamilyProfileDto From(FamilyProfile p) => new(p.Id, p.OwnerUserId, p.FullName, p.Relationship.ToString(), p.BirthDate, p.Dni, p.CreatedAtUtc);
}
