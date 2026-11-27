using MediatR;
using PayId.Identity.Application.Ports.Out;
using PayId.Shared.Domain;

namespace PayId.Identity.Application.Validations;

/// <summary>US3: consulta el estado de una validación del propio usuario.</summary>
public sealed record GetIdentityValidationQuery(Guid ValidationId, Guid RequesterId) : IRequest<IdentityValidationDto>;

public sealed class GetIdentityValidationQueryHandler(IIdentityValidationRepository validations)
    : IRequestHandler<GetIdentityValidationQuery, IdentityValidationDto>
{
    private readonly IIdentityValidationRepository _validations = validations;

    public async Task<IdentityValidationDto> Handle(GetIdentityValidationQuery request, CancellationToken ct)
    {
        var validation = await _validations.FindByIdAsync(request.ValidationId, ct)
            ?? throw new NotFoundException("La validación no existe.");
        if (validation.UserId != request.RequesterId)
            throw new ForbiddenException("La validación pertenece a otro usuario.");
        return IdentityValidationDto.From(validation);
    }
}
