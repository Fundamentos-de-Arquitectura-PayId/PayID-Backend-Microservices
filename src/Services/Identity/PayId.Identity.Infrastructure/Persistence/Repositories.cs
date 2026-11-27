using Microsoft.EntityFrameworkCore;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;

namespace PayId.Identity.Infrastructure.Persistence;

public sealed class UserAccountRepository(IdentityDbContext context) : IUserAccountRepository
{
    private readonly IdentityDbContext _context = context;

    public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct) => _context.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<UserAccount?> FindByIdentifierAsync(string identifier, CancellationToken ct)
    {
        var normalized = identifier.Trim().ToLowerInvariant();
        return _context.Users.FirstOrDefaultAsync(u => u.Email == normalized || u.Phone == identifier, ct);
    }

    public Task<bool> ExistsAsync(string? email, string? phone, CancellationToken ct) =>
        _context.Users.AnyAsync(u => (email != null && u.Email == email) || (phone != null && u.Phone == phone), ct);

    public void Add(UserAccount account) => _context.Users.Add(account);
}

public sealed class IdentityValidationRepository(IdentityDbContext context) : IIdentityValidationRepository
{
    private readonly IdentityDbContext _context = context;

    public Task<IdentityValidation?> FindByIdAsync(Guid id, CancellationToken ct) => _context.Validations.FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<IdentityValidation?> FindByDocumentAsync(Guid documentId, CancellationToken ct) =>
        _context.Validations.FirstOrDefaultAsync(v => v.DocumentId == documentId, ct);

    public async Task<IReadOnlyList<IdentityValidation>> ListPendingAsync(int take, CancellationToken ct) =>
        await _context.Validations.Where(v => v.Status == ValidationStatus.Pending)
            .OrderBy(v => v.RequestedAtUtc).Take(take).ToListAsync(ct);

    public void Add(IdentityValidation validation) => _context.Validations.Add(validation);
}
