using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.ClinicalIntake;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Operations.ClinicalIntake.Controllers;

[ApiController, ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/clinical-intake")]
[Authorize(Policy = "ChainAdministration"), RequireModule("core"), RequirePermission("clinical.view")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), RequestSizeLimit(16384)]
public sealed class ClinicalIntakeController(ISender sender) : BaseController
{
    [HttpPost("patients/search"), RequirePermission("clinical.view")]
    public async Task<IActionResult> FindPatients(SearchPatientsRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SearchPatientsQuery(request), ct).ConfigureAwait(false));
    }

    [HttpPost("patients"), RequirePermission("clinical.register")]
    public async Task<IActionResult> Register(RegisterPatientRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RegisterPatientCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("patients/merge"), RequirePermission("clinical.merge")]
    public async Task<IActionResult> Merge(MergePatientsRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new MergePatientsCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("branches"), RequirePermission("clinical.intake")]
    public async Task<IActionResult> Branches(CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetIntakeBranchesQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("branches/{branchId:guid}/patients/{patientId:guid}/prescriptions"), RequirePermission("clinical.intake")]
    public async Task<IActionResult> ListIntakes(Guid branchId, Guid patientId, CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetPrescriptionIntakesQuery(branchId, patientId, page), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("branches/{branchId:guid}/prescriptions"), RequirePermission("clinical.intake")]
    public async Task<IActionResult> Record(Guid branchId, RecordPrescriptionIntakeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordPrescriptionIntakeCommand(branchId, request), ct)
            .ConfigureAwait(false));
    }
}
