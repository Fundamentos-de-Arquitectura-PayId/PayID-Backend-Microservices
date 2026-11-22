using PayId.Identity.Domain.Model;

namespace PayId.Identity.Application.Ports.Out;

/// <summary>Puerto de salida: persistencia de cuentas.</summary>
public interface IUserAccountRepository
{
    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<UserAccount?> FindByIdentifierAsync(string identifier, CancellationToken ct);
    Task<bool> ExistsAsync(string? email, string? phone, CancellationToken ct);
    void Add(UserAccount account);
}

/// <summary>Puerto de salida: persistencia de validaciones de identidad.</summary>
public interface IIdentityValidationRepository
{
    Task<IdentityValidation?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<IdentityValidation?> FindByDocumentAsync(Guid documentId, CancellationToken ct);
    Task<IReadOnlyList<IdentityValidation>> ListPendingAsync(int take, CancellationToken ct);
    void Add(IdentityValidation validation);
}

/// <summary>Confirma la transacción (incluye los mensajes del Outbox).</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
