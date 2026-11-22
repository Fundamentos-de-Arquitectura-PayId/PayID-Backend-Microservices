namespace PayId.Shared.Application;

/// <summary>Resultado paginado estándar de las consultas.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int Size, int Total);
