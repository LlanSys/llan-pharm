using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record RecordPrescriptionReleaseDecisionCommand(Guid BranchId, Guid IntakeId, Guid RegimenRevisionId, RecordPrescriptionReleaseDecisionRequest Request)
    : IRequest<AppResponse<PrescriptionReleaseDecisionResponse>>, INoCacheInvalidation;
