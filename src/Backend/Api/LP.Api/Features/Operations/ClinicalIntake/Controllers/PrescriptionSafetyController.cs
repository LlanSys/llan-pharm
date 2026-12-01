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
[Route("api/v{version:apiVersion}/operations/clinical-intake/branches/{branchId:guid}/prescriptions/{intakeId:guid}/safety")]
[Authorize(Policy = "ChainAdministration"), RequireModule("core")]
[RequirePermission("clinical.view"), RequirePermission("clinical.intake")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), RequestSizeLimit(16384)]
public sealed class PrescriptionSafetyController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission("clinical.safety")]
    public async Task<IActionResult> History(Guid branchId, Guid intakeId, CancellationToken ct, int page = 0)
    {
        var response = await sender.Send(new GetPrescriptionSafetyQuery(branchId, intakeId, page), ct)
            .ConfigureAwait(false);

        return HandleResponse(response);
    }

    [HttpPost, RequirePermission("clinical.safety")]
    public async Task<IActionResult> Record(Guid branchId, Guid intakeId, RecordPrescriptionSafetyRequest request,
        CancellationToken ct)
    {
        var response = await sender.Send(new RecordPrescriptionSafetyCommand(branchId, intakeId, request), ct)
            .ConfigureAwait(false);

        return HandleResponse(response);
    }

    [HttpPost("diagnosis/search"), RequirePermission("clinical.safety")]
    public async Task<IActionResult> DiagnosisCodes(Guid branchId, Guid intakeId, SearchDiagnosisCatalogRequest request,
        CancellationToken ct)
    {
        var response = await sender.Send(new SearchDiagnosisCatalogQuery(branchId, intakeId, request), ct)
            .ConfigureAwait(false);

        return HandleResponse(response);
    }
}
