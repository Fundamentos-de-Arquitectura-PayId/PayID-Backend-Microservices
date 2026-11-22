using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Domain.Model;

namespace PayId.Payments.Infrastructure.Adapters.Gateways;

/// <summary>Política Polly común: timeout por intento, 2 reintentos con backoff y circuit breaker.</summary>
public static class GatewayResilience
{
    public static ResiliencePipeline Create() => new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = 2,
            Delay = TimeSpan.FromMilliseconds(200),
            BackoffType = DelayBackoffType.Exponential,
            ShouldHandle = new PredicateBuilder().Handle<TimeoutRejectedException>().Handle<HttpRequestException>()
        })
        .AddCircuitBreaker(new CircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,
            MinimumThroughput = 5,
            SamplingDuration = TimeSpan.FromSeconds(30),
            BreakDuration = TimeSpan.FromSeconds(15),
            ShouldHandle = new PredicateBuilder().Handle<TimeoutRejectedException>().Handle<HttpRequestException>().Handle<ExternalServiceUnavailableException>()
        })
        .AddTimeout(TimeSpan.FromSeconds(5))
        .Build();

    public static async Task<T> ExecuteAsync<T>(ResiliencePipeline pipeline, Func<CancellationToken, ValueTask<T>> action, CancellationToken ct)
    {
        try
        {
            return await pipeline.ExecuteAsync(action, ct);
        }
        catch (Exception ex) when (ex is TimeoutRejectedException or BrokenCircuitException or HttpRequestException)
        {
            throw new ExternalServiceUnavailableException("Servicio externo no disponible.", ex);
        }
    }
}

/// <summary>Decorador con Polly sobre la pasarela de pagos. El paymentId viaja como clave de idempotencia.</summary>
public sealed class ResilientPaymentGateway(IPaymentGateway inner) : IPaymentGateway
{
    private readonly IPaymentGateway _inner = inner;
    private readonly ResiliencePipeline _pipeline = GatewayResilience.Create();

    public Task<GatewayChargeResult> ChargeAsync(Guid paymentId, decimal amount, string? paymentToken, CancellationToken ct) =>
        GatewayResilience.ExecuteAsync(_pipeline, async token => await _inner.ChargeAsync(paymentId, amount, paymentToken, token), ct);

    public Task RefundAsync(Guid paymentId, string reference, decimal amount, CancellationToken ct) =>
        GatewayResilience.ExecuteAsync(_pipeline, async token => { await _inner.RefundAsync(paymentId, reference, amount, token); return true; }, ct);
}

/// <summary>Decorador con Polly sobre el operador de transporte.</summary>
public sealed class ResilientTransportOperatorGateway(ITransportOperatorGateway inner) : ITransportOperatorGateway
{
    private readonly ITransportOperatorGateway _inner = inner;
    private readonly ResiliencePipeline _pipeline = GatewayResilience.Create();

    public Task<string> RechargeAsync(Guid paymentId, TransportOperator @operator, string cardNumber, decimal amount, CancellationToken ct) =>
        GatewayResilience.ExecuteAsync(_pipeline, async token => await _inner.RechargeAsync(paymentId, @operator, cardNumber, amount, token), ct);
}
