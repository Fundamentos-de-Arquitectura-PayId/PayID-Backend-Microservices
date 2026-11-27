using System.Net;
using System.Net.Http.Json;
using Polly.CircuitBreaker;
using Polly.Timeout;
using PayId.Identity.Application.Ports.Out;

namespace PayId.Identity.Infrastructure.Reniec;

public sealed class ReniecOptions
{
    public const string Section = "Reniec";
    /// <summary>URL del servicio RENIEC/PIDE. Vacía = se usa el simulador.</summary>
    public string? BaseUrl { get; set; }
    public bool RetryPendingEnabled { get; set; } = true;
    public int RetryIntervalSeconds { get; set; } = 60;
}

/// <summary>Adaptador HTTP hacia RENIEC con reintentos, timeout y circuit breaker (Polly).</summary>
public sealed class HttpReniecGateway(HttpClient http) : IReniecGateway
{
    private readonly HttpClient _http = http;

    private sealed record ReniecResponse(string? Dni, string? FullName);

    public async Task<ReniecResult> VerifyAsync(string dni, CancellationToken ct)
    {
        try
        {
            using var response = await _http.GetAsync($"dni/{dni}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return new ReniecResult(false, null, "El DNI no figura en RENIEC.");
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<ReniecResponse>(ct);
            return new ReniecResult(true, body?.FullName, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or BrokenCircuitException or TaskCanceledException)
        {
            throw new ReniecUnavailableException("RENIEC no está disponible.", ex);
        }
    }
}

/// <summary>
/// Simulador de RENIEC para desarrollo y pruebas (no hay acceso real a PIDE).
/// Reglas: DNI que empieza con "99" → no existe; DNI que empieza con "55" → servicio no disponible; otro → válido.
/// </summary>
public sealed class SimulatedReniecGateway : IReniecGateway
{
    public Task<ReniecResult> VerifyAsync(string dni, CancellationToken ct)
    {
        if (dni.StartsWith("55", StringComparison.Ordinal))
            throw new ReniecUnavailableException("RENIEC simulado: servicio no disponible.");
        if (dni.StartsWith("99", StringComparison.Ordinal))
            return Task.FromResult(new ReniecResult(false, null, "El DNI no figura en RENIEC."));
        return Task.FromResult(new ReniecResult(true, null, null));
    }
}
