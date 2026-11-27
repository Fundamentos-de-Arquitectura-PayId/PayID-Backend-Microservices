using PayId.Documents.Domain.Model;

namespace PayId.Documents.Domain.Repositories;

public interface IDocumentRepository
{
    Task<Document?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Document>> ListByOwnerAsync(Guid ownerUserId, Guid? profileId, CancellationToken ct);
    Task<bool> ExistsAsync(Guid ownerUserId, DocumentType type, string number, CancellationToken ct);
    Task<IReadOnlyList<Document>> ListWithExpiryBeforeAsync(DateOnly limit, CancellationToken ct);
    void Add(Document document);
}

public interface IRenewalRepository
{
    Task<Renewal?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> HasOpenRenewalAsync(Guid documentId, CancellationToken ct);
    void Add(Renewal renewal);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
