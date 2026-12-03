using LP.Api.Common.Authorization;
using LP.Application.Features.Operations.StockFoundation;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Operations.StockFoundation.Controllers;

public sealed partial class StockFoundationController
{
    [HttpGet("stocktakes")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetStocktakes([FromQuery] Guid locationId, CancellationToken ct, [FromQuery] int page = 0)
    {
        return HandleResponse(await sender.Send(new GetStocktakesQuery(locationId, page), ct).ConfigureAwait(false));
    }

    [HttpGet("stocktakes/{id:guid}")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetStocktake(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetStocktakeQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("stocktakes")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> StartStocktake(StartStocktakeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new StartStocktakeCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("stocktakes/{id:guid}/checkpoint")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> RefreshStocktakeCheckpoint(Guid id, StocktakeCheckpointRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RefreshStocktakeCheckpointCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("stocktakes/{id:guid}/submit")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> SubmitStocktake(Guid id, SubmitStocktakeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SubmitStocktakeCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("stocktakes/{id:guid}/review")]
    [RequirePermission("stock.approve")]
    public async Task<IActionResult> ReviewStocktake(Guid id, ReviewStocktakeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReviewStocktakeCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/dispatch")]
    [RequirePermission("stock.transfer")]
    public async Task<IActionResult> DispatchStockTransfer(Guid id, DispatchStockTransferRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DispatchStockTransferCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("transfers/{id:guid}/discrepancies")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetTransferDiscrepancies(Guid id, CancellationToken ct, [FromQuery] int page = 0)
    {
        return HandleResponse(await sender.Send(new GetTransferDiscrepanciesQuery(id, page), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/discrepancies")]
    [RequirePermission("stock.transfer")]
    public async Task<IActionResult> ReportTransferDiscrepancy(Guid id, ReportTransferDiscrepancyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReportTransferDiscrepancyCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/discrepancies/{reportId:guid}/review")]
    [RequirePermission("stock.approve")]
    public async Task<IActionResult> ReviewTransferDiscrepancy(Guid id, Guid reportId, ReviewTransferDiscrepancyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReviewTransferDiscrepancyCommand(id, reportId, request), ct).ConfigureAwait(false));
    }

    [HttpGet("reorder-proposal")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetReorderProposal([FromQuery] Guid locationId, [FromQuery] Guid productId,
        [FromQuery] long minimum, [FromQuery] long target, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReorderProposalQuery(locationId, productId, minimum, target), ct).ConfigureAwait(false));
    }
}
