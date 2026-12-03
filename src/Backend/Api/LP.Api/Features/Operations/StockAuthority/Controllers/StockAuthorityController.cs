using Asp.Versioning;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.StockAuthority;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LP.Api.Common.Authorization;
namespace LP.Api.Features.Operations.StockAuthority.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/stock/authority")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("core")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(4096)]
public sealed class StockAuthorityController(ISender sender) : BaseController
{
    [HttpGet("info")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> Info(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetStockSigningInfoQuery(), ct).ConfigureAwait(false));
    }
    [HttpGet("tills")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> Tills(Guid? branchId, CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetAllocationTillsQuery(branchId, page), ct).ConfigureAwait(false));
    }
    [HttpGet("windows")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> Windows(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetAuthorityWindowsQuery(page), ct).ConfigureAwait(false));
    }
    [HttpGet("allocations")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> Allocations(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetStockAllocationsQuery(page), ct).ConfigureAwait(false));
    }
    [HttpPost("windows")]
    [RequirePermission("stock.allocate")]
    public async Task<IActionResult> Open(OpenAuthorityWindowRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new OpenAuthorityWindowCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("allocations")]
    [RequirePermission("stock.allocate")]
    public async Task<IActionResult> Issue(IssueStockAllocationRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new IssueStockAllocationCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("windows/{id:guid}/close-unused")]
    [RequirePermission("stock.allocate")]
    public async Task<IActionResult> Close(Guid id, AuthorityReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CloseAuthorityWindowCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpPost("allocations/{id:guid}/revoke")]
    [RequirePermission("stock.allocate")]
    public async Task<IActionResult> Revoke(Guid id, AuthorityReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeStockAllocationCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpGet("unused-returns")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> Returns(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetStockBudgetReturnsQuery(page), ct).ConfigureAwait(false));
    }
    [HttpPost("unused-returns")]
    [RequestSizeLimit(12288)]
    [RequirePermission("stock.allocate")]
    public async Task<IActionResult> ReturnUnused(CompleteUnusedBudgetReturnRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CompleteUnusedBudgetReturnCommand(request), ct).ConfigureAwait(false));
    }

}
