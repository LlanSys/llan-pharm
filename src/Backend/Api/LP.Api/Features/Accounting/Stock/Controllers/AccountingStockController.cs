using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Accounting.Stock;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Accounting.Stock.Controllers;

/// <summary>Stock valuation and its postings: the posting queue and exceptions, the valuation report and write-downs.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(65536)]
public sealed class AccountingStockController(ISender sender) : BaseController
{
    [HttpGet("books/{bookId:guid}/stock-postings")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> StockPostings(Guid bookId, [FromQuery] string? status, [FromQuery] int page, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetStockPostingsQuery(bookId, status ?? StockPostingStatuses.Open, page), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("stock-postings/process")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> Process(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ProcessStockPostingsCommand(), ct).ConfigureAwait(false));
    }

    [HttpPost("stock-postings/{id:guid}/unit-cost")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> SupplyCost(Guid id, SupplyStockCostRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SupplyStockCostCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/stock-valuation")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Valuation(Guid bookId, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetStockValuationQuery(bookId, branchId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/write-downs")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> WriteDowns(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetWriteDownsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("write-downs")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> CreateWriteDown(CreateWriteDownRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateWriteDownCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("write-downs/{id:guid}/post")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> PostWriteDown(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostWriteDownCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("write-downs/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> DiscardWriteDown(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardWriteDownCommand(id), ct).ConfigureAwait(false));
    }
}
