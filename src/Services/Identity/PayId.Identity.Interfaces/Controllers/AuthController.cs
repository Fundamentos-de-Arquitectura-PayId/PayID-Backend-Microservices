using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Identity.Application;
using PayId.Identity.Application.Auth;
using PayId.Identity.Interfaces.Resources;

namespace PayId.Identity.Interfaces.Controllers;

/// <summary>Autenticación (US16, US22).</summary>
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>Inicia sesión y emite tokens. Tras 5 intentos fallidos la cuenta se bloquea 15 minutos.</summary>
    /// <response code="200">Credenciales válidas.</response>
    /// <response code="401">Credenciales inválidas.</response>
    /// <response code="423">Cuenta bloqueada temporalmente.</response>
    [HttpPost("login")]
    [ProducesResponseType<AuthTokensDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<AuthTokensDto>> Login([FromBody] LoginRequest request, CancellationToken ct) =>
        Ok(await _sender.Send(new LoginCommand(request.Identifier, request.Password), ct));

    /// <summary>Renueva el access token (rota el refresh token).</summary>
    /// <response code="200">Tokens renovados.</response>
    /// <response code="401">Refresh token inválido o expirado.</response>
    [HttpPost("refresh")]
    [ProducesResponseType<AuthTokensDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthTokensDto>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct) =>
        Ok(await _sender.Send(new RefreshTokenCommand(request.RefreshToken), ct));

    /// <summary>Cierra la sesión revocando el refresh token.</summary>
    /// <response code="204">Sesión cerrada.</response>
    /// <response code="401">Falta el access token.</response>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        await _sender.Send(new LogoutCommand(request.RefreshToken), ct);
        return NoContent();
    }
}
