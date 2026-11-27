using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Security.Application;
using PayId.Security.Application.Devices;
using PayId.Security.Application.Incidents;
using PayId.Security.Interfaces.Resources;
using PayId.Shared.Application;

namespace PayId.Security.Interfaces.Controllers;

/// <summary>Dispositivos de confianza (Sprint 2).</summary>
[ApiController]
[Authorize]
[Route("api/v1/devices")]
[Produces("application/json")]
public sealed class DevicesController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Registra un dispositivo; si ya existe, actualiza su última conexión.</summary>
    /// <response code="201">Dispositivo nuevo.</response>
    /// <response code="200">Dispositivo existente actualizado.</response>
    /// <response code="400">Límite de 5 dispositivos activos.</response>
    [HttpPost]
    [ProducesResponseType<DeviceDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<DeviceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DeviceDto>> Register([FromBody] RegisterDeviceRequest request, CancellationToken ct)
    {
        var result = await _sender.Send(new RegisterDeviceCommand(_currentUser.UserId, request.DeviceId, request.Name, request.Platform, request.PushToken), ct);
        return result.Created ? Created($"/api/v1/devices/{result.Device.Id}", result.Device) : Ok(result.Device);
    }

    /// <summary>Lista los dispositivos activos.</summary>
    /// <response code="200">Dispositivos.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DeviceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DeviceDto>>> List(CancellationToken ct) =>
        Ok(await _sender.Send(new ListDevicesQuery(_currentUser.UserId), ct));

    /// <summary>Revoca un dispositivo.</summary>
    /// <response code="204">Revocado.</response>
    /// <response code="403">Pertenece a otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        await _sender.Send(new RevokeDeviceCommand(id, _currentUser.UserId), ct);
        return NoContent();
    }
}

/// <summary>Incidentes de seguridad del usuario (propuesto).</summary>
[ApiController]
[Authorize]
[Route("api/v1/security/incidents")]
[Produces("application/json")]
public sealed class IncidentsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Lista los incidentes de seguridad del usuario (por ejemplo, bloqueos de cuenta).</summary>
    /// <response code="200">Incidentes.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<IncidentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<IncidentDto>>> List(CancellationToken ct) =>
        Ok(await _sender.Send(new ListIncidentsQuery(_currentUser.UserId), ct));
}
