using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record GetPrescriptionRegimensQuery(Guid BranchId, Guid IntakeId, int Page)
    : IRequest<AppResponse<PageResponse<PrescriptionRegimenResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Prescription, patient and clinical intake data is safety-relevant and written by many workflows; it must show current state.";
}
