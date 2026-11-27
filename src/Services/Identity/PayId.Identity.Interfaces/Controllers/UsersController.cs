using MediatR;
using Microsoft.AspNetCore.Mvc;
using PayId.Identity.Application;
using PayId.Identity.Application.Users;
using PayId.Identity.Interfaces.Resources;

namespace PayId.Identity.Interfaces.Controllers;

/// <summary>Registro de cuentas (US1).</summary>
[ApiController]
[Route("api/v1/users")]
[Produces("application/json")]
public sealed class UsersController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>Crea una cuenta con correo o celular.</summary>
    /// <response code="201">Cuenta creada.</response>
    /// <response code="400">Datos inválidos o contraseña débil.</response>
    /// <response code="409">El correo o celular ya está registrado.</response>
    [HttpPost]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterUserRequest request, CancellationToken ct)
    {
        var user = await _sender.Send(new RegisterUserCommand(request.Email, request.Phone, request.FullName, request.Dni, request.Password), ct);
        return Created($"/api/v1/users/{user.Id}", user);
    }
}
