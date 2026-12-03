using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.Enrollment;
using LP.SharedKernel.Features.Operations.Enrollment.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace LP.Api.Features.Operations.Enrollment.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("core")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class BranchEnrollmentController(ISender sender) : BaseController
{
    [HttpGet("branches")]
    [RequirePermission("branches.view")]
    public async Task<IActionResult> Branches(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBranchesQuery(), ct).ConfigureAwait(false));
    }
    [HttpPost("branches")]
    [RequirePermission("branches.manage")]
    public async Task<IActionResult> CreateBranch(CreateBranchRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateBranchCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("branches/{id:guid}/deactivate")]
    [RequirePermission("branches.manage")]
    public async Task<IActionResult> DeactivateBranch(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DeactivateBranchCommand(id), ct).ConfigureAwait(false));
    }
    [HttpGet("branches/{id:guid}/tills")]
    [RequirePermission("tills.manage")]
    public async Task<IActionResult> Tills(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetTillsQuery(id), ct).ConfigureAwait(false));
    }
    [HttpPost("enrollments")]
    [RequirePermission("tills.manage")]
    public async Task<IActionResult> Issue(IssueEnrollmentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new IssueEnrollmentCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("tills/{id:guid}/revoke")]
    [RequirePermission("tills.manage")]
    public async Task<IActionResult> Revoke(Guid id, RevokeTillRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeTillCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpGet("enrollment-audit")]
    [RequirePermission("tills.manage")]
    public async Task<IActionResult> Audit(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetEnrollmentAuditQuery(), ct).ConfigureAwait(false));
    }
}
