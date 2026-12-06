using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using LP.Domain.Features.Operations.ProfessionalAccess.Enums;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.Operations.ProfessionalAccess;

public sealed record AssessProfessionalAccessQuery(Guid BranchId, ProfessionalAction Action, bool Offline = false) : IRequest<AppResponse<ProfessionalAccessDecision>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Professional credentials, permits and branch authority gate regulated actions and must show current state.";
}
