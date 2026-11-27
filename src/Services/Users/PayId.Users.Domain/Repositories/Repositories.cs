using PayId.Users.Domain.Model;

namespace PayId.Users.Domain.Repositories;

public interface IUserProfileRepository
{
    Task<UserProfile?> FindAsync(Guid userId, CancellationToken ct);
    void Add(UserProfile profile);
}

public interface IFamilyProfileRepository
{
    Task<FamilyProfile?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FamilyProfile>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct);
    Task<int> CountByOwnerAsync(Guid ownerUserId, CancellationToken ct);
    void Add(FamilyProfile profile);
    void Remove(FamilyProfile profile);
}

public interface IPinHasher
{
    string Hash(string pin);
    bool Verify(string pin, string hash);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
