using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Academic.Application;
using PayId.Academic.Domain.Model;
using PayId.Shared.Application;

namespace PayId.Academic.Interfaces.Controllers;

/// <summary>Registro de credencial académica.</summary>
public sealed class RegisterCredentialRequest
{
    /// <summary>Universidad emisora.</summary>
    /// <example>Universidad Peruana de Ciencias Aplicadas</example>
    [Required, MaxLength(160)]
    public string University { get; init; } = string.Empty;

    /// <summary>Denominación del grado o título.</summary>
    /// <example>Bachiller en Ingeniería de Software</example>
    [Required, MaxLength(200)]
    public string DegreeName { get; init; } = string.Empty;

    /// <summary>Tipo: Bachelor, ProfessionalTitle, Master o Doctorate.</summary>
    /// <example>Bachelor</example>
    [Required]
    public DegreeType DegreeType { get; init; }

    /// <summary>Código del diploma registrado en SUNEDU.</summary>
    /// <example>UPC-2025-004512</example>
    [Required, MaxLength(30)]
    public string DiplomaCode { get; init; } = string.Empty;
}

/// <summary>Credenciales académicas verificadas con SUNEDU (propuesto).</summary>
[ApiController]
[Authorize]
[Route("api/v1/academic/credentials")]
[Produces("application/json")]
public sealed class CredentialsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Registra una credencial y la verifica con SUNEDU.</summary>
    /// <response code="201">Credencial registrada (Verified, Rejected o Pending).</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="409">Ya estaba registrada.</response>
    [HttpPost]
    [ProducesResponseType<CredentialDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CredentialDto>> Register([FromBody] RegisterCredentialRequest request, CancellationToken ct)
    {
        var credential = await _sender.Send(new RegisterCredentialCommand(_currentUser.UserId, request.University, request.DegreeName, request.DegreeType, request.DiplomaCode), ct);
        return CreatedAtAction(nameof(Get), new { id = credential.Id }, credential);
    }

    /// <summary>Lista las credenciales del usuario.</summary>
    /// <response code="200">Credenciales.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CredentialDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CredentialDto>>> List(CancellationToken ct) =>
        Ok(await _sender.Send(new ListCredentialsQuery(_currentUser.UserId), ct));

    /// <summary>Detalle de una credencial propia.</summary>
    /// <response code="200">Credencial.</response>
    /// <response code="403">Pertenece a otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<CredentialDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CredentialDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetCredentialQuery(id, _currentUser.UserId), ct));
}
