using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record SearchDiagnosisCatalogQuery(Guid BranchId, Guid IntakeId, SearchDiagnosisCatalogRequest Request)
    : IRequest<AppResponse<IReadOnlyList<DiagnosisCatalogEntry>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Prescription, patient and clinical intake data is safety-relevant and written by many workflows; it must show current state.";
}
