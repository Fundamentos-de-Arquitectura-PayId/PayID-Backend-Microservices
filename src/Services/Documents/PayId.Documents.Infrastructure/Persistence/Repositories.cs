using Microsoft.EntityFrameworkCore;
using PayId.Documents.Domain.Model;
using PayId.Documents.Domain.Repositories;

namespace PayId.Documents.Infrastructure.Persistence;

public sealed class DocumentRepository(DocumentsDbContext context) : IDocumentRepository
{
    private readonly DocumentsDbContext _context = context;

    public Task<Document?> FindAsync(Guid id, CancellationToken ct) => _context.Documents.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Document>> ListByOwnerAsync(Guid ownerUserId, Guid? profileId, CancellationToken ct) =>
        await _context.Documents.Where(d => d.OwnerUserId == ownerUserId && (profileId == null || d.ProfileId == profileId))
            .OrderBy(d => d.Type).ThenBy(d => d.CreatedAtUtc).ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid ownerUserId, DocumentType type, string number, CancellationToken ct) =>
        _context.Documents.AnyAsync(d => d.OwnerUserId == ownerUserId && d.Type == type && d.Number == number, ct);

    public async Task<IReadOnlyList<Document>> ListWithExpiryBeforeAsync(DateOnly limit, CancellationToken ct) =>
        await _context.Documents.Where(d => d.ExpiryDate != null && d.ExpiryDate <= limit && d.Status != DocumentStatus.Expired).ToListAsync(ct);

    public void Add(Document document) => _context.Documents.Add(document);
}

public sealed class RenewalRepository(DocumentsDbContext context) : IRenewalRepository
{
    private readonly DocumentsDbContext _context = context;

    public Task<Renewal?> FindAsync(Guid id, CancellationToken ct) => _context.Renewals.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<bool> HasOpenRenewalAsync(Guid documentId, CancellationToken ct) =>
        _context.Renewals.AnyAsync(r => r.DocumentId == documentId && (r.Status == RenewalStatus.Requested || r.Status == RenewalStatus.InProgress), ct);

    public void Add(Renewal renewal) => _context.Renewals.Add(renewal);
}
