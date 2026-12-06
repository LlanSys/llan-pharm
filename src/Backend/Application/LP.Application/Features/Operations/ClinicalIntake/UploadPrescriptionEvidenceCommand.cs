using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record UploadPrescriptionEvidenceCommand(Guid BranchId, Guid IntakeId, Guid OperationId, long Length, Stream Content)
    : IRequest<AppResponse<PrescriptionEvidenceResponse>>, INoCacheInvalidation;
