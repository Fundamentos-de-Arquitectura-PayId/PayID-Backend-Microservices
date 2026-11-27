using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Compliance.Application;
using PayId.Compliance.Domain.Model;
using PayId.Shared.Application;

namespace PayId.Compliance.Interfaces.Controllers;

/// <summary>Cambio de consentimiento.</summary>
public sealed class UpdateConsentRequest
{
    /// <summary>true = otorga, false = revoca.</summary>
    /// <example>true</example>
    public bool Granted { get; init; }

    /// <summary>Versión del documento legal aceptado.</summary>
    /// <example>2026-01</example>
    [Required, MaxLength(20)]
    public string Version { get; init; } = string.Empty;
}

/// <summary>Consentimientos de tratamiento de datos (Ley 29733).</summary>
[ApiController]
[Authorize]
[Route("api/v1/compliance/consents")]
[Produces("application/json")]
public sealed class ConsentsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Consentimientos vigentes del usuario.</summary>
    /// <response code="200">Un elemento por tipo de consentimiento.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ConsentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConsentDto>>> List(CancellationToken ct) =>
        Ok(await _sender.Send(new GetConsentsQuery(_currentUser.UserId), ct));

    /// <summary>Otorga o revoca un consentimiento (propuesto). Publica ConsentUpdated.</summary>
    /// <param name="type">TermsAndConditions, PrivacyPolicy, ReniecDataSharing o Marketing.</param>
    /// <param name="request">Decisión y versión.</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="200">Consentimiento actualizado.</response>
    /// <response code="400">Intento de revocar un consentimiento obligatorio.</response>
    [HttpPut("{type}")]
    [ProducesResponseType<ConsentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ConsentDto>> Update(ConsentType type, [FromBody] UpdateConsentRequest request, CancellationToken ct) =>
        Ok(await _sender.Send(new UpdateConsentCommand(_currentUser.UserId, type, request.Granted, request.Version,
            HttpContext.Connection.RemoteIpAddress?.ToString()), ct));

    /// <summary>Historial de cambios de consentimiento (propuesto).</summary>
    /// <response code="200">Cambios, más recientes primero.</response>
    [HttpGet("history")]
    [ProducesResponseType<IReadOnlyList<ConsentRecordDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConsentRecordDto>>> History(CancellationToken ct) =>
        Ok(await _sender.Send(new GetConsentHistoryQuery(_currentUser.UserId), ct));
}
