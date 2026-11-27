using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Audit.Application;
using PayId.Shared.Application;

namespace PayId.Audit.Interfaces.Controllers;

/// <summary>Consulta del log de auditoría (propuesto).</summary>
[ApiController]
[Authorize]
[Route("api/v1/audit/events")]
[Produces("application/json")]
public sealed class AuditController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Eventos registrados, del más reciente al más antiguo. Sin rol "auditor" solo se ven los eventos propios.</summary>
    /// <param name="userId">Usuario (solo auditores pueden indicar otro usuario).</param>
    /// <param name="eventType">Tipo de evento, por ejemplo PaymentCompleted.</param>
    /// <param name="from">Desde (UTC).</param>
    /// <param name="to">Hasta (UTC).</param>
    /// <param name="page">Página (desde 1).</param>
    /// <param name="size">Tamaño de página (1 a 200).</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="200">Página de eventos.</response>
    /// <response code="403">Consulta de otro usuario sin rol auditor.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<AuditEntryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<AuditEntryDto>>> Search([FromQuery] Guid? userId, [FromQuery] string? eventType,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int page = 1, [FromQuery] int size = 50, CancellationToken ct = default)
    {
        var isAuditor = User.HasClaim("role", "auditor");
        return Ok(await _sender.Send(new SearchAuditEntriesQuery(_currentUser.UserId, isAuditor, userId, eventType, from, to, page, size), ct));
    }
}
