using MediatR;
using PayId.Identity.Application.Ports.Out;

namespace PayId.Identity.Application.Validations;

/// <summary>Reintenta las validaciones pendientes (ejecutado por un job en segundo plano).</summary>
public sealed record RetryPendingValidationsCommand(int BatchSize = 20) : IRequest<int>;

public sealed class RetryPendingValidationsCommandHandler(
    IIdentityValidationRepository validations,
    IUserAccountRepository accounts,
    ReniecValidationProcessor processor,
    IUnitOfWork unitOfWork) : IRequestHandler<RetryPendingValidationsCommand, int>
{
    private readonly IIdentityValidationRepository _validations = validations;
    private readonly IUserAccountRepository _accounts = accounts;
    private readonly ReniecValidationProcessor _processor = processor;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<int> Handle(RetryPendingValidationsCommand request, CancellationToken ct)
    {
        var pending = await _validations.ListPendingAsync(request.BatchSize, ct);
        foreach (var validation in pending)
        {
            var account = await _accounts.FindByIdAsync(validation.UserId, ct);
            if (account is not null) await _processor.ProcessAsync(validation, account, ct);
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return pending.Count;
    }
}
