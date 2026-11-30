using Asp.Versioning;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.StockAuthority;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LP.Infrastructure.Middleware;
using Microsoft.AspNetCore.RateLimiting;
namespace LP.Api.Features.Operations.StockAuthority.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/stock-allocations")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(4096)]
[EnableRateLimiting("AuthPolicy")]
public sealed class StockAllocationDeliveryController(ISender sender) : BaseController
{
    [HttpPost("challenge")]
    public async Task<IActionResult> Challenge(AllocationChallengeRequest request, CancellationToken ct)
    {
        if (HttpContext.Items[TenantResolutionMiddleware.ResolvedTenantItem] is not Guid)
        {
            return BadRequest();
        }
        return HandleResponse(await sender.Send(new AllocationChallengeCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("download")]
    public async Task<IActionResult> Download(DownloadAllocationsRequest request, CancellationToken ct)
    {
        if (HttpContext.Items[TenantResolutionMiddleware.ResolvedTenantItem] is not Guid)
        {
            return BadRequest();
        }
        return HandleResponse(await sender.Send(new DownloadAllocationsCommand(request), ct).ConfigureAwait(false));
    }
}
