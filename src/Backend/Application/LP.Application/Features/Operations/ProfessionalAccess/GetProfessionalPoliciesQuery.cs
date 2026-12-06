using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed record GetProfessionalPoliciesQuery(int Page = 0, Guid? BranchId = null, bool OnlyMine = false) : IRequest<AppResponse<PageResponse<ProfessionalPolicyResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Professional credentials, permits and branch authority gate regulated actions and must show current state.";
}
