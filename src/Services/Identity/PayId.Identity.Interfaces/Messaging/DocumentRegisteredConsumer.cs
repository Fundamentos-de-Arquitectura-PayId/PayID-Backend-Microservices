using MediatR;
using Microsoft.Extensions.Options;
using PayId.Identity.Application.Validations;
using PayId.Identity.Infrastructure.Reniec;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Interfaces.Messaging;

/// <summary>US3: al registrarse un DNI en Documentos se inicia la validación contra RENIEC.</summary>
public sealed class DocumentRegisteredConsumer(ISender sender) : IIntegrationEventHandler<DocumentRegistered>
{
    private readonly ISender _sender = sender;

    public async Task HandleAsync(DocumentRegistered @event, CancellationToken ct)
    {
        if (!string.Equals(@event.Type, "DNI", StringComparison.OrdinalIgnoreCase)) return;
        await _sender.Send(new RequestIdentityValidationCommand(@event.OwnerUserId, @event.Number, @event.DocumentId), ct);
    }
}

/// <summary>Reintenta periódicamente las validaciones que quedaron pendientes por indisponibilidad de RENIEC.</summary>
public sealed class PendingValidationsRetryJob(IServiceScopeFactory scopes, IOptions<ReniecOptions> options, ILogger<PendingValidationsRetryJob> logger)
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopes = scopes;
    private readonly ReniecOptions _options = options.Value;
    private readonly ILogger _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.RetryPendingEnabled) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(_options.RetryIntervalSeconds), stoppingToken);
            try
            {
                using var scope = _scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RetryPendingValidationsCommand(), stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Falló el reintento de validaciones pendientes");
            }
        }
    }
}
