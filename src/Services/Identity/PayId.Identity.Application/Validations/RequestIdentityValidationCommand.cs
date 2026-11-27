using MediatR;
using Microsoft.Extensions.Logging;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Application.Validations;

/// <summary>US3: solicita la validación del DNI de un usuario contra RENIEC.</summary>
public sealed record RequestIdentityValidationCommand(Guid UserId, string Dni, Guid? DocumentId) : IRequest<IdentityValidationDto>;

public sealed class RequestIdentityValidationCommandHandler(
    IUserAccountRepository accounts,
    IIdentityValidationRepository validations,
    ReniecValidationProcessor processor,
    IEventPublisher events,
    IUnitOfWork unitOfWork,
    IClock clock) : IRequestHandler<RequestIdentityValidationCommand, IdentityValidationDto>
{
    private readonly IUserAccountRepository _accounts = accounts;
    private readonly IIdentityValidationRepository _validations = validations;
    private readonly ReniecValidationProcessor _processor = processor;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<IdentityValidationDto> Handle(RequestIdentityValidationCommand request, CancellationToken ct)
    {
        if (request.DocumentId is { } documentId && await _validations.FindByDocumentAsync(documentId, ct) is { } existing)
            return IdentityValidationDto.From(existing); // idempotencia ante eventos repetidos

        var account = await _accounts.FindByIdAsync(request.UserId, ct)
            ?? throw new NotFoundException("No existe el usuario a validar.");
        var validation = IdentityValidation.Request(account.Id, request.Dni, request.DocumentId, _clock.UtcNow);
        _validations.Add(validation);
        await _events.PublishAsync(new DniValidationRequested(validation.Id, account.Id, validation.Dni, validation.DocumentId), ct);
        await _processor.ProcessAsync(validation, account, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return IdentityValidationDto.From(validation);
    }
}

/// <summary>Consulta RENIEC y resuelve la validación; si RENIEC no está disponible la deja Pendiente.</summary>
public sealed class ReniecValidationProcessor(IReniecGateway reniec, IEventPublisher events, IClock clock, ILogger<ReniecValidationProcessor> logger)
{
    private readonly IReniecGateway _reniec = reniec;
    private readonly IEventPublisher _events = events;
    private readonly IClock _clock = clock;
    private readonly ILogger _logger = logger;

    public async Task ProcessAsync(IdentityValidation validation, UserAccount account, CancellationToken ct)
    {
        validation.RegisterAttempt();
        ReniecResult result;
        try
        {
            result = await _reniec.VerifyAsync(validation.Dni, ct);
        }
        catch (ReniecUnavailableException ex)
        {
            _logger.LogWarning(ex, "RENIEC no disponible; la validación {ValidationId} queda pendiente", validation.Id);
            validation.MarkStillPending("RENIEC no disponible; se reintentará automáticamente.");
            return;
        }

        if (result.Found)
        {
            validation.Verify(_clock.UtcNow);
            account.MarkIdentityVerified(validation.Dni);
            await _events.PublishAsync(new IdentityValidated(validation.Id, account.Id, validation.Dni, validation.DocumentId), ct);
        }
        else
        {
            var reason = result.Reason ?? "El DNI no figura en RENIEC.";
            validation.Reject(reason, _clock.UtcNow);
            await _events.PublishAsync(new IdentityValidationRejected(validation.Id, account.Id, validation.Dni, validation.DocumentId, reason), ct);
        }
    }
}
