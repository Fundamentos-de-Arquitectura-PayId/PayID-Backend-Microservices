using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Documents.Application;
using PayId.Documents.Application.Commands;
using PayId.Documents.Application.Queries;
using PayId.Documents.Interfaces.Resources;
using PayId.Shared.Application;

namespace PayId.Documents.Interfaces.Controllers;

/// <summary>Documentos digitales (US3, US4, US11, US17).</summary>
[ApiController]
[Authorize]
[Route("api/v1/documents")]
[Produces("application/json")]
public sealed class DocumentsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Registra un documento del titular o de un perfil familiar.</summary>
    /// <response code="201">Documento registrado (DNI queda en PendingValidation).</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="409">El documento ya estaba registrado.</response>
    [HttpPost]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DocumentDto>> Register([FromBody] RegisterDocumentRequest request, CancellationToken ct)
    {
        var document = await _sender.Send(new RegisterDocumentCommand(_currentUser.UserId, request.ProfileId, request.Type, request.Number, request.IssueDate, request.ExpiryDate), ct);
        return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
    }

    /// <summary>Lista los documentos del usuario (filtro opcional por perfil familiar).</summary>
    /// <param name="profileId">Perfil familiar.</param>
    /// <response code="200">Lista de documentos.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DocumentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DocumentDto>>> List([FromQuery] Guid? profileId, CancellationToken ct) =>
        Ok(await _sender.Send(new ListDocumentsQuery(_currentUser.UserId, profileId), ct));

    /// <summary>Detalle de un documento propio.</summary>
    /// <response code="200">Documento.</response>
    /// <response code="403">Pertenece a otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DocumentDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetDocumentQuery(id, _currentUser.UserId), ct));

    /// <summary>Elimina un documento propio.</summary>
    /// <response code="204">Eliminado.</response>
    /// <response code="403">Pertenece a otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _sender.Send(new DeleteDocumentCommand(id, _currentUser.UserId), ct);
        return NoContent();
    }

    /// <summary>Inicia la renovación de un documento (US4).</summary>
    /// <response code="201">Renovación solicitada.</response>
    /// <response code="400">El documento no es renovable.</response>
    /// <response code="409">Ya hay una renovación en curso.</response>
    [HttpPost("{id:guid}/renewals")]
    [ProducesResponseType<RenewalDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RenewalDto>> RequestRenewal(Guid id, [FromBody] RequestRenewalRequest request, CancellationToken ct)
    {
        var renewal = await _sender.Send(new RequestRenewalCommand(id, _currentUser.UserId, request.Notes), ct);
        return Created($"/api/v1/renewals/{renewal.Id}", renewal);
    }

    /// <summary>Paquete firmado de documentos activos para uso sin conexión (US11). Expuesto en el gateway como /mobile/v1/documents/offline-package.</summary>
    /// <response code="200">Paquete con firma HMAC-SHA256.</response>
    [HttpGet("offline-package")]
    [ProducesResponseType<OfflinePackageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OfflinePackageDto>> OfflinePackage(CancellationToken ct) =>
        Ok(await _sender.Send(new GetOfflinePackageQuery(_currentUser.UserId), ct));
}

/// <summary>Seguimiento de renovaciones (US4).</summary>
[ApiController]
[Authorize]
[Route("api/v1/renewals")]
[Produces("application/json")]
public sealed class RenewalsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Estado de una renovación propia.</summary>
    /// <response code="200">Renovación.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<RenewalDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RenewalDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetRenewalQuery(id, _currentUser.UserId), ct));
}
