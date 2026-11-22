namespace PayId.Identity.Application.Ports.Out;

/// <summary>Respuesta de RENIEC para un DNI.</summary>
public sealed record ReniecResult(bool Found, string? FullName, string? Reason);

/// <summary>RENIEC no respondió (timeout, circuito abierto o error del servicio).</summary>
public sealed class ReniecUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Puerto de salida hacia RENIEC.</summary>
public interface IReniecGateway
{
    Task<ReniecResult> VerifyAsync(string dni, CancellationToken ct);
}
