using PayId.Academic.Domain.Model;

namespace PayId.Academic.Domain.Repositories;

public interface ICredentialRepository
{
    Task<AcademicCredential?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AcademicCredential>> ListByUserAsync(Guid userId, CancellationToken ct);
    Task<bool> ExistsAsync(Guid userId, string diplomaCode, CancellationToken ct);
    void Add(AcademicCredential credential);
}

public sealed record SuneduResult(bool Found, string? Reason);

public sealed class SuneduUnavailableException(string message) : Exception(message);

/// <summary>Consulta al Registro Nacional de Grados y Títulos de SUNEDU.</summary>
public interface ISuneduGateway
{
    Task<SuneduResult> VerifyAsync(string diplomaCode, string university, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);
}
