namespace PayId.Shared.Domain;

/// <summary>Regla de negocio incumplida (HTTP 400).</summary>
public class DomainException(string message, string code = "domain_error") : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Recurso inexistente (HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Conflicto con el estado actual, por ejemplo datos duplicados (HTTP 409).</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>Credenciales inválidas o token ausente (HTTP 401).</summary>
public sealed class UnauthorizedException(string message) : Exception(message);

/// <summary>El usuario no tiene permiso sobre el recurso (HTTP 403).</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>Cuenta bloqueada temporalmente (HTTP 423).</summary>
public sealed class LockedException(string message, DateTime lockoutEndUtc) : Exception(message)
{
    public DateTime LockoutEndUtc { get; } = lockoutEndUtc;
}
