using Microsoft.EntityFrameworkCore;
using PayId.Users.Domain.Model;
using PayId.Users.Domain.Repositories;

namespace PayId.Users.Infrastructure.Persistence;

public sealed class UserProfileRepository(UsersDbContext context) : IUserProfileRepository
{
    private readonly UsersDbContext _context = context;

    public Task<UserProfile?> FindAsync(Guid userId, CancellationToken ct) => _context.Profiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
    public void Add(UserProfile profile) => _context.Profiles.Add(profile);
}

public sealed class FamilyProfileRepository(UsersDbContext context) : IFamilyProfileRepository
{
    private readonly UsersDbContext _context = context;

    public Task<FamilyProfile?> FindAsync(Guid id, CancellationToken ct) => _context.FamilyProfiles.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<FamilyProfile>> ListByOwnerAsync(Guid ownerUserId, CancellationToken ct) =>
        await _context.FamilyProfiles.Where(p => p.OwnerUserId == ownerUserId).OrderBy(p => p.CreatedAtUtc).ToListAsync(ct);

    public Task<int> CountByOwnerAsync(Guid ownerUserId, CancellationToken ct) => _context.FamilyProfiles.CountAsync(p => p.OwnerUserId == ownerUserId, ct);

    public void Add(FamilyProfile profile) => _context.FamilyProfiles.Add(profile);
    public void Remove(FamilyProfile profile) => _context.FamilyProfiles.Remove(profile);
}

public sealed class BCryptPinHasher : IPinHasher
{
    public string Hash(string pin) => BCrypt.Net.BCrypt.HashPassword(pin, workFactor: 11);
    public bool Verify(string pin, string hash) => BCrypt.Net.BCrypt.Verify(pin, hash);
}
