using LP.SharedKernel.Features.ControlPlane;
using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.ControlPlane.Demo;
using LP.Domain.Shared.Contracts.Common;
namespace LP.Api.Features.ControlPlane.Demo.Controllers;

[ApiController, ApiVersion("1.0"), Authorize]
[Route("api/v{version:apiVersion}/control-plane/demo")]
public sealed class DemoController(ISender sender, ICurrentActorProvider actor) : BaseController
{
    [HttpPost("reset")]
    [RequirePermission(PlatformPermissions.ResetDemo)]
    public async Task<IActionResult> Reset(CancellationToken ct)
        => HandleResponse(await sender.Send(new ResetDemoCommand(actor.ActorId), ct).ConfigureAwait(false));

    [HttpPost("enter")]
    [RequirePermission(PlatformPermissions.EnterDemo)]
    public async Task<IActionResult> Enter(CancellationToken cancellationToken, [FromQuery] bool readOnly = false)
        => HandleResponse(await sender.Send(new EnterDemoCommand(actor.ActorId, readOnly), cancellationToken).ConfigureAwait(false));
}
