using MediatR;
using PayId.Documents.Application.Commands;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Documents.Interfaces.Messaging;

/// <summary>US3: RENIEC confirmó el DNI → el documento pasa a Active.</summary>
public sealed class IdentityValidatedConsumer(ISender sender) : IIntegrationEventHandler<IdentityValidated>
{
    private readonly ISender _sender = sender;

    public async Task HandleAsync(IdentityValidated @event, CancellationToken ct)
    {
        if (@event.DocumentId is { } id) await _sender.Send(new ApplyIdentityValidationResultCommand(id, true, null), ct);
    }
}

/// <summary>US3: RENIEC rechazó el DNI → el documento pasa a Rejected.</summary>
public sealed class IdentityValidationRejectedConsumer(ISender sender) : IIntegrationEventHandler<IdentityValidationRejected>
{
    private readonly ISender _sender = sender;

    public async Task HandleAsync(IdentityValidationRejected @event, CancellationToken ct)
    {
        if (@event.DocumentId is { } id) await _sender.Send(new ApplyIdentityValidationResultCommand(id, false, @event.Reason), ct);
    }
}

/// <summary>US9: revisa periódicamente los vencimientos (por defecto cada 6 horas).</summary>
public sealed class DocumentExpirationJob(IServiceScopeFactory scopes, IConfiguration config, ILogger<DocumentExpirationJob> logger) : BackgroundService
{
    private readonly IServiceScopeFactory _scopes = scopes;
    private readonly IConfiguration _config = config;
    private readonly ILogger _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_config.GetValue("ExpirationScan:Enabled", true)) return;
        var interval = TimeSpan.FromMinutes(_config.GetValue("ExpirationScan:IntervalMinutes", 360));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ScanDocumentExpirationsCommand(), stoppingToken);
                _logger.LogInformation("Vencimientos: {Expiring} por vencer, {Expired} vencidos", result.Expiring, result.Expired);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Falló la revisión de vencimientos");
            }
            await Task.Delay(interval, stoppingToken);
        }
    }
}
