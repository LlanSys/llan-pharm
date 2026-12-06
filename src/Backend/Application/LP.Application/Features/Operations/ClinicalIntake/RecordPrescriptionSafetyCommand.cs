using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record RecordPrescriptionSafetyCommand(Guid BranchId, Guid IntakeId, RecordPrescriptionSafetyRequest Request)
    : IRequest<AppResponse<PrescriptionSafetyRevisionResponse>>, INoCacheInvalidation;
