using Polly;
using Polly.Timeout;
using PayId.Academic.Domain.Repositories;

namespace PayId.Academic.Infrastructure.Sunedu;

/// <summary>
/// Simulador de SUNEDU (no hay API pública). Reglas: código que empieza con "X" → no figura;
/// con "UNAV" → servicio no disponible; cualquier otro → verificado. Envuelto con timeout de Polly.
/// </summary>
public sealed class SimulatedSuneduGateway : ISuneduGateway
{
    private readonly ResiliencePipeline _pipeline = new ResiliencePipelineBuilder().AddTimeout(TimeSpan.FromSeconds(5)).Build();

    public async Task<SuneduResult> VerifyAsync(string diplomaCode, string university, CancellationToken ct)
    {
        try
        {
            return await _pipeline.ExecuteAsync(token => diplomaCode switch
            {
                _ when diplomaCode.StartsWith("UNAV", StringComparison.Ordinal) => throw new SuneduUnavailableException("SUNEDU simulado no disponible."),
                _ when diplomaCode.StartsWith("X", StringComparison.Ordinal) => ValueTask.FromResult(new SuneduResult(false, "El diploma no figura en el registro de SUNEDU.")),
                _ => ValueTask.FromResult(new SuneduResult(true, null))
            }, ct);
        }
        catch (TimeoutRejectedException)
        {
            throw new SuneduUnavailableException("SUNEDU no respondió a tiempo.");
        }
    }
}
