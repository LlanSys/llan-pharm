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
[Route("api/v{version:apiVersion}/operations/clinical-intake/branches/{branchId:guid}/prescriptions/{intakeId:guid}/regimens")]
[Authorize(Policy = "ChainAdministration"), RequireModule("core")]
[RequirePermission("clinical.view"), RequirePermission("clinical.intake"), RequirePermission("clinical.regimen")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None), RequestSizeLimit(32768)]
public sealed class PrescriptionRegimenController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission("clinical.regimen")]
    public async Task<IActionResult> History(Guid branchId, Guid intakeId, CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetPrescriptionRegimensQuery(branchId, intakeId, page), ct)
            .ConfigureAwait(false));
    }

    [HttpPost, RequirePermission("clinical.regimen")]
    public async Task<IActionResult> Record(Guid branchId, Guid intakeId, RecordPrescriptionRegimenRequest request,
        CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecordPrescriptionRegimenCommand(branchId, intakeId, request), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("products/search"), RequirePermission("clinical.regimen")]
    public async Task<IActionResult> Products(Guid branchId, Guid intakeId, SearchRegimenProductsRequest request,
        CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SearchRegimenProductsQuery(branchId, intakeId, request), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("review"), RequirePermission("professional.review")]
    public async Task<IActionResult> Review(Guid branchId, Guid intakeId, ReviewPrescriptionRegimenRequest request,
        CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReviewPrescriptionRegimenCommand(branchId, intakeId, request), ct)
            .ConfigureAwait(false));
    }
}
