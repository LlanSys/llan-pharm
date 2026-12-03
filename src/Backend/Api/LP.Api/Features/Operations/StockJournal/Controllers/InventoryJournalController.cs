using Asp.Versioning;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.StockJournal;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.Infrastructure.Middleware;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MediatR;
namespace LP.Api.Features.Operations.StockJournal.Controllers;

[ApiController, ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/stock-journal")]
[AllowAnonymous, EnableRateLimiting("ApiPolicy")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), RequestSizeLimit(524288)]
public sealed class InventoryJournalController(ISender sender) : BaseController
{
    [HttpPost("inspect")]
    public async Task<IActionResult> Inspect(JournalDeviceProof request, CancellationToken ct)
    {
        if (HttpContext.Items[TenantResolutionMiddleware.ResolvedTenantItem] is not Guid)
        {
            return BadRequest();
        }

        return HandleResponse(await sender.Send(new InspectInventoryJournalCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("upload")]
    public async Task<IActionResult> Upload(UploadInventoryJournalRequest request, CancellationToken ct)
    {
        if (HttpContext.Items[TenantResolutionMiddleware.ResolvedTenantItem] is not Guid)
        {
            return BadRequest();
        }

        return HandleResponse(await sender.Send(new UploadInventoryJournalCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("settle")]
    public async Task<IActionResult> Settle(SettleInventoryWindowRequest request, CancellationToken ct)
    {
        if (HttpContext.Items[TenantResolutionMiddleware.ResolvedTenantItem] is not Guid)
        {
            return BadRequest();
        }

        return HandleResponse(await sender.Send(new SettleInventoryWindowCommand(request), ct).ConfigureAwait(false));
    }
}
