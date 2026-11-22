using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Shared.Application;
using PayId.Users.Application;
using PayId.Users.Application.Profiles;
using PayId.Users.Interfaces.Resources;

namespace PayId.Users.Interfaces.Controllers;

/// <summary>Perfil y PIN del titular (Sprint 2).</summary>
[ApiController]
[Authorize]
[Route("api/v1/users/{id:guid}")]
[Produces("application/json")]
public sealed class UsersController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Consulta el perfil propio.</summary>
    /// <response code="200">Perfil.</response>
    /// <response code="403">No es el propio usuario.</response>
    /// <response code="404">El perfil aún no existe.</response>
    [HttpGet("profile")]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDto>> GetProfile(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetUserProfileQuery(id, _currentUser.UserId), ct));

    /// <summary>Actualiza los datos personales.</summary>
    /// <response code="200">Perfil actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="403">No es el propio usuario.</response>
    [HttpPut("profile")]
    [ProducesResponseType<UserProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile(Guid id, [FromBody] UpdateProfileRequest request, CancellationToken ct) =>
        Ok(await _sender.Send(new UpdateUserProfileCommand(id, _currentUser.UserId, request.FullName, request.Phone, request.Address, request.BirthDate), ct));

    /// <summary>Define o cambia el PIN transaccional.</summary>
    /// <response code="204">PIN actualizado.</response>
    /// <response code="400">PIN inválido o predecible.</response>
    /// <response code="401">PIN actual incorrecto.</response>
    /// <response code="403">No es el propio usuario.</response>
    [HttpPut("pin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePin(Guid id, [FromBody] ChangePinRequest request, CancellationToken ct)
    {
        await _sender.Send(new ChangePinCommand(id, _currentUser.UserId, request.CurrentPin, request.NewPin), ct);
        return NoContent();
    }
}
