using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Payments.Application;
using PayId.Payments.Application.UseCases;
using PayId.Payments.Interfaces.Rest.Resources;
using PayId.Shared.Application;

namespace PayId.Payments.Interfaces.Rest.Controllers;

/// <summary>Pagos: recargas de transporte (US5) y deudas (US6).</summary>
[ApiController]
[Authorize]
[Route("api/v1/payments")]
[Produces("application/json")]
public sealed class PaymentsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Recarga una tarjeta de transporte. Repetir la misma Idempotency-Key devuelve el pago original sin cobrar de nuevo.</summary>
    /// <param name="idempotencyKey">Clave única por operación (por ejemplo, un UUID generado por la app).</param>
    /// <param name="request">Datos de la recarga.</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="201">Pago procesado (Completed o Rejected con motivo).</response>
    /// <response code="200">Reintento con la misma Idempotency-Key: se devuelve el pago original.</response>
    /// <response code="400">Monto fuera de rango o falta Idempotency-Key.</response>
    /// <response code="404">La tarjeta no existe.</response>
    [HttpPost("top-ups")]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDto>> TopUp([FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] TopUpRequest request, CancellationToken ct) =>
        ToResult(await _sender.Send(new TopUpTransportCardCommand(_currentUser.UserId, idempotencyKey, request.CardId, request.Amount, request.Method, request.PaymentToken), ct));

    /// <summary>Lista las deudas del usuario (SAT, MTC) sincronizadas con el proveedor (propuesto).</summary>
    /// <response code="200">Deudas.</response>
    [HttpGet("debts")]
    [ProducesResponseType<IReadOnlyList<DebtDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DebtDto>>> Debts(CancellationToken ct) =>
        Ok(await _sender.Send(new ListDebtsQuery(_currentUser.UserId), ct));

    /// <summary>Paga una deuda pendiente.</summary>
    /// <param name="id">Deuda.</param>
    /// <param name="idempotencyKey">Clave única por operación.</param>
    /// <param name="request">Medio de pago.</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="201">Pago procesado.</response>
    /// <response code="200">Reintento idempotente.</response>
    /// <response code="404">La deuda no existe.</response>
    /// <response code="409">La deuda ya fue pagada.</response>
    [HttpPost("debts/{id:guid}/pay")]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentDto>> PayDebt(Guid id, [FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] PayDebtRequest request, CancellationToken ct) =>
        ToResult(await _sender.Send(new PayDebtCommand(_currentUser.UserId, idempotencyKey, id, request.Method, request.PaymentToken), ct));

    /// <summary>Consulta un pago propio.</summary>
    /// <response code="200">Pago.</response>
    /// <response code="403">Pertenece a otro usuario.</response>
    /// <response code="404">No existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _sender.Send(new GetPaymentQuery(id, _currentUser.UserId), ct));

    private ActionResult<PaymentDto> ToResult(PaymentResult result) =>
        result.Replayed ? Ok(result.Payment) : Created($"/api/v1/payments/{result.Payment.Id}", result.Payment);
}

/// <summary>Historial de transacciones (US7).</summary>
[ApiController]
[Authorize]
[Route("api/v1/transactions")]
[Produces("application/json")]
public sealed class TransactionsController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Movimientos de billetera y tarjetas, del más reciente al más antiguo.</summary>
    /// <param name="page">Página (desde 1).</param>
    /// <param name="size">Tamaño de página (1 a 100).</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="200">Página de movimientos.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<TransactionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TransactionDto>>> List([FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        Ok(await _sender.Send(new ListTransactionsQuery(_currentUser.UserId, null, page, size), ct));
}
