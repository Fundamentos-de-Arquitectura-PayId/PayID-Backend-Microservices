using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Notifications.Application;
using PayId.Shared.Application;

namespace PayId.Notifications.Interfaces.Controllers;

/// <summary>Centro de notificaciones (US10, US21).</summary>
[ApiController]
[Authorize]
[Route("api/v1/notifications")]
[Produces("application/json")]
public sealed class NotificationsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Bandeja de notificaciones paginada.</summary>
    /// <param name="page">Página (desde 1).</param>
    /// <param name="size">Tamaño de página (1 a 100).</param>
    /// <param name="unreadOnly">Solo no leídas.</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="200">Página de notificaciones.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<NotificationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<NotificationDto>>> List([FromQuery] int page = 1, [FromQuery] int size = 20,
        [FromQuery] bool unreadOnly = false, CancellationToken ct = default) =>
        Ok(await _sender.Send(new ListNotificationsQuery(_currentUser.UserId, unreadOnly, page, size), ct));

    /// <summary>Cantidad de notificaciones no leídas (propuesto, para el badge de la app).</summary>
    /// <response code="200">Contador.</response>
    [HttpGet("unread-count")]
    [ProducesResponseType<UnreadCountDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UnreadCountDto>> UnreadCount(CancellationToken ct) =>
        Ok(await _sender.Send(new CountUnreadQuery(_currentUser.UserId), ct));

    /// <summary>Marca una notificación como leída.</summary>
    /// <response code="204">Marcada como leída.</response>
    /// <response code="403">Pertenece a otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await _sender.Send(new MarkNotificationReadCommand(id, _currentUser.UserId), ct);
        return NoContent();
    }
}
