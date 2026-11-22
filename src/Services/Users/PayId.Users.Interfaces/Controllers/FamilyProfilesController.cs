using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Shared.Application;
using PayId.Users.Application;
using PayId.Users.Application.Family;
using PayId.Users.Interfaces.Resources;

namespace PayId.Users.Interfaces.Controllers;

/// <summary>Perfiles familiares del titular (US2).</summary>
[ApiController]
[Authorize]
[Route("api/v1/profiles")]
[Produces("application/json")]
public sealed class FamilyProfilesController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Agrega un perfil familiar (máximo 5).</summary>
    /// <response code="201">Perfil creado.</response>
    /// <response code="400">Datos inválidos o límite alcanzado.</response>
    [HttpPost]
    [ProducesResponseType<FamilyProfileDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FamilyProfileDto>> Create([FromBody] FamilyProfileRequest request, CancellationToken ct)
    {
        var profile = await _sender.Send(new CreateFamilyProfileCommand(_currentUser.UserId, request.FullName, request.Relationship, request.BirthDate, request.Dni), ct);
        return CreatedAtAction(nameof(Get), new { id = profile.Id }, profile);
    }

    /// <summary>Lista los perfiles familiares del titular.</summary>
    /// <response code="200">Perfiles.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FamilyProfileDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FamilyProfileDto>>> List(CancellationToken ct) =>
        Ok(await _sender.Send(new ListFamilyProfilesQuery(_currentUser.UserId), ct));

    /// <summary>Detalle de un perfil familiar.</summary>
    /// <response code="200">Perfil.</response>
    /// <response code="403">Pertenece a otro titular.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<FamilyProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FamilyProfileDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetFamilyProfileQuery(id, _currentUser.UserId), ct));

    /// <summary>Actualiza un perfil familiar.</summary>
    /// <response code="200">Perfil actualizado.</response>
    /// <response code="403">Pertenece a otro titular.</response>
    /// <response code="404">No existe.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<FamilyProfileDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FamilyProfileDto>> Update(Guid id, [FromBody] FamilyProfileRequest request, CancellationToken ct) =>
        Ok(await _sender.Send(new UpdateFamilyProfileCommand(id, _currentUser.UserId, request.FullName, request.Relationship, request.BirthDate, request.Dni), ct));

    /// <summary>Elimina un perfil familiar.</summary>
    /// <response code="204">Eliminado.</response>
    /// <response code="403">Pertenece a otro titular.</response>
    /// <response code="404">No existe.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _sender.Send(new DeleteFamilyProfileCommand(id, _currentUser.UserId), ct);
        return NoContent();
    }
}
