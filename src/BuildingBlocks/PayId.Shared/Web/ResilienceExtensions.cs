using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace PayId.Shared.Web;

public static class ResilienceExtensions
{
    /// <summary>Reintentos, timeout y Circuit Breaker (Polly) para adaptadores HTTP externos.</summary>
    public static IHttpClientBuilder AddPayIdResilience(this IHttpClientBuilder builder)
    {
        builder.AddStandardResilienceHandler(o =>
        {
            o.Retry.MaxRetryAttempts = 3;
            o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);
            o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
        });
        return builder;
    }
}
