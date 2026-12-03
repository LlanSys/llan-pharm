using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Api.Features.Operations.ClinicalIntake.Dtos;
using LP.Application.Features.Operations.ClinicalIntake;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LP.Api.Features.Operations.ClinicalIntake.Controllers;

[ApiController, ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/clinical-intake/branches/{branchId:guid}/prescriptions/{intakeId:guid}/evidence")]
[Authorize(Policy = "ChainAdministration"), RequireModule("core")]
[RequirePermission("clinical.view"), RequirePermission("clinical.intake")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PrescriptionEvidenceController(ISender sender) : BaseController
{
    [HttpGet, RequirePermission("clinical.evidence")]
    public async Task<IActionResult> List(Guid branchId, Guid intakeId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ListPrescriptionEvidenceQuery(branchId, intakeId), ct)
            .ConfigureAwait(false));
    }

    [HttpPost, RequirePermission("clinical.evidence"), EnableRateLimiting("FileUploadPolicy")]
    [RequestSizeLimit(PrescriptionEvidenceLimits.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = PrescriptionEvidenceLimits.MaxRequestBytes,
        MemoryBufferThreshold = PrescriptionEvidenceLimits.MaxRequestBytes, ValueCountLimit = 4)]
    public async Task<IActionResult> Upload(Guid branchId, Guid intakeId, [FromForm] PrescriptionEvidenceUploadForm form,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);
        using var stream = form.File.OpenReadStream();
        var command = new UploadPrescriptionEvidenceCommand(branchId, intakeId, form.OperationId, form.File.Length,
            stream);

        return HandleResponse(await sender.Send(command, ct).ConfigureAwait(false));
    }

    [HttpPost("{evidenceId:guid}/check"), RequirePermission("clinical.evidence")]
    [EnableRateLimiting("FileUploadPolicy"), RequestSizeLimit(1024)]
    public async Task<IActionResult> Check(Guid branchId, Guid intakeId, Guid evidenceId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CheckPrescriptionEvidenceCommand(branchId, intakeId, evidenceId),
            ct).ConfigureAwait(false));
    }

    [HttpGet("{evidenceId:guid}/content"), RequirePermission("clinical.evidence")]
    public async Task<IActionResult> Download(Guid branchId, Guid intakeId, Guid evidenceId, CancellationToken ct)
    {
        var response = await sender.Send(new DownloadPrescriptionEvidenceQuery(branchId, intakeId, evidenceId), ct)
            .ConfigureAwait(false);

        return HandleResponse(response, onSuccess: result =>
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            Response.Headers.ContentSecurityPolicy = "sandbox";
            var file = result.Data!;
            return File(file.Content, file.ContentType, file.FileName);
        });
    }
}
