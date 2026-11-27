using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Identity.Application;
using PayId.Identity.Application.Validations;
using PayId.Identity.Interfaces.Resources;
using PayId.Shared.Application;

namespace PayId.Identity.Interfaces.Controllers;

/// <summary>Validación de identidad contra RENIEC (US3).</summary>
[ApiController]
[Authorize]
[Route("api/v1/identity/validations")]
[Produces("application/json")]
public sealed class IdentityValidationsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Solicita la validación del DNI del usuario autenticado.</summary>
    /// <response code="201">RENIEC respondió: la validación quedó Verified o Rejected.</response>
    /// <response code="202">RENIEC no disponible: la validación quedó Pending y se reintentará.</response>
    /// <response code="400">DNI inválido.</response>
    [HttpPost]
    [ProducesResponseType<IdentityValidationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<IdentityValidationDto>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IdentityValidationDto>> RequestValidation([FromBody] IdentityValidationRequest request, CancellationToken ct)
    {
        var result = await _sender.Send(new RequestIdentityValidationCommand(_currentUser.UserId, request.Dni, request.DocumentId), ct);
        var location = $"/api/v1/identity/validations/{result.Id}";
        return result.Status == "Pending" ? Accepted(location, result) : Created(location, result);
    }

    /// <summary>Consulta el estado de una validación propia.</summary>
    /// <response code="200">Estado actual.</response>
    /// <response code="403">La validación es de otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<IdentityValidationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdentityValidationDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetIdentityValidationQuery(id, _currentUser.UserId), ct));
}
