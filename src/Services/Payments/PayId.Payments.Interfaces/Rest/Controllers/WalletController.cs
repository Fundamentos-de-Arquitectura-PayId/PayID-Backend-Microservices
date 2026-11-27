using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayId.Payments.Application;
using PayId.Payments.Application.UseCases;
using PayId.Payments.Domain.Model;
using PayId.Payments.Interfaces.Rest.Resources;
using PayId.Shared.Application;

namespace PayId.Payments.Interfaces.Rest.Controllers;

/// <summary>Billetera (US19 y Sprint 2) y tarjetas de transporte (US5).</summary>
[ApiController]
[Authorize]
[Route("api/v1/wallet")]
[Produces("application/json")]
public sealed class WalletController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    private readonly ISender _sender = sender;
    private readonly ICurrentUser _currentUser = currentUser;

    /// <summary>Tarjetas de transporte vinculadas.</summary>
    /// <response code="200">Tarjetas (número enmascarado).</response>
    [HttpGet("cards")]
    [ProducesResponseType<IReadOnlyList<TransportCardDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TransportCardDto>>> Cards(CancellationToken ct) =>
        Ok(await _sender.Send(new ListTransportCardsQuery(_currentUser.UserId), ct));

    /// <summary>Vincula una tarjeta de transporte (propuesto).</summary>
    /// <response code="201">Tarjeta vinculada.</response>
    /// <response code="400">Número inválido.</response>
    /// <response code="409">Ya estaba vinculada.</response>
    [HttpPost("cards")]
    [ProducesResponseType<TransportCardDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TransportCardDto>> LinkCard([FromBody] LinkCardRequest request, CancellationToken ct)
    {
        var card = await _sender.Send(new LinkTransportCardCommand(_currentUser.UserId, request.CardNumber, request.Operator, request.Alias), ct);
        return Created($"/api/v1/wallet/cards/{card.Id}", card);
    }

    /// <summary>Saldo de la billetera.</summary>
    /// <response code="200">Saldo en soles.</response>
    [HttpGet("balance")]
    [ProducesResponseType<WalletBalanceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<WalletBalanceDto>> Balance(CancellationToken ct) =>
        Ok(await _sender.Send(new GetWalletBalanceQuery(_currentUser.UserId), ct));

    /// <summary>Recarga la billetera con tarjeta.</summary>
    /// <param name="idempotencyKey">Clave única por operación.</param>
    /// <param name="request">Monto y token de tarjeta.</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="201">Recarga procesada.</response>
    /// <response code="200">Reintento idempotente.</response>
    /// <response code="400">Monto fuera de rango.</response>
    [HttpPost("recharge")]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaymentDto>> Recharge([FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] WalletRechargeRequest request, CancellationToken ct) =>
        ToResult(await _sender.Send(new RechargeWalletCommand(_currentUser.UserId, idempotencyKey, request.Amount, request.PaymentToken), ct));

    /// <summary>Transfiere saldo a otra billetera PayID.</summary>
    /// <param name="idempotencyKey">Clave única por operación.</param>
    /// <param name="request">Destinatario y monto.</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="201">Transferencia procesada (Rejected si no hay saldo).</response>
    /// <response code="200">Reintento idempotente.</response>
    /// <response code="400">Monto fuera de rango o transferencia a sí mismo.</response>
    [HttpPost("transfer")]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<PaymentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaymentDto>> Transfer([FromHeader(Name = "Idempotency-Key"), Required] string idempotencyKey,
        [FromBody] TransferRequest request, CancellationToken ct) =>
        ToResult(await _sender.Send(new TransferCommand(_currentUser.UserId, idempotencyKey, request.ToUserId, request.Amount, request.Description), ct));

    /// <summary>Movimientos de la billetera.</summary>
    /// <param name="page">Página (desde 1).</param>
    /// <param name="size">Tamaño de página (1 a 100).</param>
    /// <param name="ct">Cancelación.</param>
    /// <response code="200">Página de movimientos de la billetera.</response>
    [HttpGet("transactions")]
    [ProducesResponseType<PagedResult<TransactionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TransactionDto>>> Transactions([FromQuery] int page = 1, [FromQuery] int size = 20, CancellationToken ct = default) =>
        Ok(await _sender.Send(new ListTransactionsQuery(_currentUser.UserId, LedgerAccounts.Wallet, page, size), ct));

    private ActionResult<PaymentDto> ToResult(PaymentResult result) =>
        result.Replayed ? Ok(result.Payment) : Created($"/api/v1/payments/{result.Payment.Id}", result.Payment);
}
