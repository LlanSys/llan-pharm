using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record RecordPrescriptionRegimenCommand(Guid BranchId, Guid IntakeId, RecordPrescriptionRegimenRequest Request)
    : IRequest<AppResponse<PrescriptionRegimenResponse>>, INoCacheInvalidation;
