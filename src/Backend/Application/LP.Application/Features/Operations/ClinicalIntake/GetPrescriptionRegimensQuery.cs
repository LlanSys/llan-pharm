using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.ClinicalIntake;

public sealed record GetPrescriptionRegimensQuery(Guid BranchId, Guid IntakeId, int Page)
    : IRequest<AppResponse<PageResponse<PrescriptionRegimenResponse>>>, ICachableRequest
{
    public string CacheGroup => "clinical-intake";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
