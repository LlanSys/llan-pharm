using Asp.Versioning;
using LP.Api.Common.Controllers;
using LP.Api.Common.Authorization;
using LP.Application.Features.Operations.StockJournal;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
namespace LP.Api.Features.Operations.StockJournal.Controllers;

[ApiController, ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/stock/authority")]
[Authorize(Policy = "ChainAdministration"), RequireModule("core")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), RequestSizeLimit(12288)]
public sealed class OfflineStaffController(ISender sender) : BaseController
{
    [HttpGet("staff-assignments"), RequirePermission("stock.view")]
    public async Task<IActionResult> Assignments(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetOfflineStaffAssignmentsQuery(page), ct).ConfigureAwait(false));
    }

    [HttpPost("staff-assignments"), RequirePermission("stock.allocate")]
    public async Task<IActionResult> Assign(AssignOfflineStaffRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AssignOfflineStaffCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("staff-assignments/{id:guid}/revoke"), RequirePermission("stock.allocate")]
    public async Task<IActionResult> Revoke(Guid id, AuthorityReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeOfflineStaffCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("staff-authorities"), RequirePermission("stock.consume")]
    public async Task<IActionResult> Authorize(StaffKeyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AuthorizeOfflineStaffCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("staff-authorities/{id:guid}"), RequirePermission("stock.consume")]
    public async Task<IActionResult> Own(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetOwnOfflineAuthorityQuery(id), ct).ConfigureAwait(false));
    }

    [HttpGet("inventory-windows"), RequirePermission("stock.view")]
    public async Task<IActionResult> Windows(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetJournalWindowsQuery(page), ct).ConfigureAwait(false));
    }
}
