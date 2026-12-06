using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record RecordPrescriptionIntakeCommand(Guid BranchId, RecordPrescriptionIntakeRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
