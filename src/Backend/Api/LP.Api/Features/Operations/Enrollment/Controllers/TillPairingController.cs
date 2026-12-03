using Asp.Versioning;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.Enrollment;
using LP.Infrastructure.Middleware;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace LP.Api.Features.Operations.Enrollment.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/pairing")]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TillPairingController(ISender sender) : BaseController
{
    [HttpPost]
    [EnableRateLimiting("AuthPolicy")]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Pair(RedeemEnrollmentRequest request, CancellationToken ct)
    {
        // Anonymous pairing requires an active, stamp/host-validated workspace selector.
        // The selector alone is not authority: the persisted one-use secret and key proof are mandatory.
        if (HttpContext.Items[TenantResolutionMiddleware.ResolvedTenantItem] is not Guid)
        {
            return BadRequest();
        }
        return HandleResponse(await sender.Send(new RedeemEnrollmentCommand(request), ct).ConfigureAwait(false));
    }
}
