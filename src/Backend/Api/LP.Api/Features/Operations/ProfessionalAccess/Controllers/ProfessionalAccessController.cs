using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.ProfessionalAccess;
using LP.Application.Features.Operations.StockFoundation;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace LP.Api.Features.Operations.ProfessionalAccess.Controllers;

[ApiController, ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/professional-access")]
[Authorize(Policy = "ChainAdministration"), RequireModule("core")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), RequestSizeLimit(131072)]
public sealed class ProfessionalAccessController(ISender sender) : BaseController
{
    [HttpGet("credentials"), RequirePermission("professional.view")]
    public async Task<IActionResult> Credentials(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetProfessionalCredentialsQuery(page), ct).ConfigureAwait(false));
    }
    [HttpGet("duties"), RequirePermission("professional.view")]
    public async Task<IActionResult> Duties(CancellationToken ct, int page = 0, Guid? branchId = null)
    {
        return HandleResponse(await sender.Send(new GetBranchDutiesQuery(page, branchId), ct).ConfigureAwait(false));
    }
    [HttpGet("premises"), RequirePermission("professional.view")]
    public async Task<IActionResult> Permits(CancellationToken ct, int page = 0, Guid? branchId = null)
    {
        return HandleResponse(await sender.Send(new GetBranchPermitsQuery(page, branchId), ct).ConfigureAwait(false));
    }
    [HttpGet("policies"), RequirePermission("professional.view")]
    public async Task<IActionResult> Policies(CancellationToken ct, int page = 0, Guid? branchId = null)
    {
        return HandleResponse(await sender.Send(new GetProfessionalPoliciesQuery(page, branchId), ct).ConfigureAwait(false));
    }
    [HttpGet("audit"), RequirePermission("professional.view")]
    public async Task<IActionResult> Audit(CancellationToken ct, int page = 0, Guid? branchId = null)
    {
        return HandleResponse(await sender.Send(new GetProfessionalAuditQuery(page, branchId), ct).ConfigureAwait(false));
    }
    [HttpGet("my-policies"), RequirePermission("professional.access")]
    public async Task<IActionResult> MyPolicies(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetProfessionalPoliciesQuery(page, null, true), ct).ConfigureAwait(false));
    }
    [HttpGet("my-credentials"), RequirePermission("professional.access")]
    public async Task<IActionResult> MyCredentials(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetProfessionalCredentialsQuery(page, true), ct).ConfigureAwait(false));
    }
    [HttpGet("my-duties"), RequirePermission("professional.access")]
    public async Task<IActionResult> MyDuties(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetBranchDutiesQuery(page, null, true), ct).ConfigureAwait(false));
    }
    [HttpGet("branches"), RequirePermission("professional.view")]
    public async Task<IActionResult> Branches(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetOwnedBranchesQuery(page), ct).ConfigureAwait(false));
    }
    [HttpPost("credentials"), RequirePermission("professional.verify")]
    public async Task<IActionResult> RecordCredential(RecordProfessionalCredentialRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordProfessionalCredentialCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("duties"), RequirePermission("professional.manage")]
    public async Task<IActionResult> AssignDuty(AssignBranchDutyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AssignBranchDutyCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("premises"), RequirePermission("professional.verify")]
    public async Task<IActionResult> RecordPremises(RecordBranchPermitRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordBranchPermitCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("policies"), RequirePermission("professional.manage")]
    public async Task<IActionResult> DraftPolicy(DraftProfessionalPolicyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DraftProfessionalPolicyCommand(request), ct).ConfigureAwait(false));
    }
    [HttpPost("policies/{id:guid}/approve"), RequirePermission("professional.approve")]
    public async Task<IActionResult> Approve(Guid id, ProfessionalReviewRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveProfessionalPolicyCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpPost("credentials/{id:guid}/revoke"), RequirePermission("professional.verify")]
    public async Task<IActionResult> RevokeProfessionalCredential(Guid id, ProfessionalReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeProfessionalCredentialCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpPost("duties/{id:guid}/revoke"), RequirePermission("professional.manage")]
    public async Task<IActionResult> RevokeBranchDuty(Guid id, ProfessionalReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeBranchDutyCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpPost("premises/{id:guid}/revoke"), RequirePermission("professional.verify")]
    public async Task<IActionResult> RevokeBranchPermit(Guid id, ProfessionalReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeBranchPermitCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpPost("policies/{id:guid}/revoke"), RequirePermission("professional.manage")]
    public async Task<IActionResult> RevokeProfessionalPolicy(Guid id, ProfessionalReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RevokeProfessionalPolicyCommand(id, request), ct).ConfigureAwait(false));
    }
    [HttpPost("branches/{id:guid}/assess-review"), RequirePermission("professional.review")]
    public async Task<IActionResult> Review(Guid id, CancellationToken ct, bool offline = false)
    {
        return HandleResponse(await sender.Send(new AssessProfessionalAccessQuery(id, ProfessionalAction.ReviewPrescription, offline), ct).ConfigureAwait(false));
    }
    [HttpPost("branches/{id:guid}/assess-substitute"), RequirePermission("professional.substitute")]
    public async Task<IActionResult> Substitute(Guid id, CancellationToken ct, bool offline = false)
    {
        return HandleResponse(await sender.Send(new AssessProfessionalAccessQuery(id, ProfessionalAction.AuthorizeSubstitution, offline), ct).ConfigureAwait(false));
    }
    [HttpPost("branches/{id:guid}/assess-release"), RequirePermission("professional.release")]
    public async Task<IActionResult> Release(Guid id, CancellationToken ct, bool offline = false)
    {
        return HandleResponse(await sender.Send(new AssessProfessionalAccessQuery(id, ProfessionalAction.ReleaseSupply, offline), ct).ConfigureAwait(false));
    }
    [HttpPost("branches/{id:guid}/assess-restricted"), RequirePermission("professional.restricted")]
    public async Task<IActionResult> Restricted(Guid id, CancellationToken ct, bool offline = false)
    {
        return HandleResponse(await sender.Send(new AssessProfessionalAccessQuery(id, ProfessionalAction.RestrictedSupply, offline), ct).ConfigureAwait(false));
    }
    [HttpPost("identities/{id:guid}/retire"), RequirePermission("professional.verify")]
    public async Task<IActionResult> RetireIdentity(Guid id, ProfessionalReasonRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RetireProfessionalIdentityCommand(id, request), ct).ConfigureAwait(false));
    }

}
