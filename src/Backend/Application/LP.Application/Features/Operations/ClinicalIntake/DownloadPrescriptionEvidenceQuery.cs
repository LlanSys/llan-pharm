using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record DownloadPrescriptionEvidenceQuery(Guid BranchId, Guid IntakeId, Guid EvidenceId)
    : IRequest<AppResponse<PrescriptionEvidenceDownload>>, ICachableRequest
{
    public string CacheGroup => "clinical-intake";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
