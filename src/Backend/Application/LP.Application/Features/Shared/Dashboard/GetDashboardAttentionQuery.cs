using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.Dashboard;

public sealed record GetDashboardAttentionQuery(DashboardAttentionAccess Access)
    : IRequest<AppResponse<IReadOnlyList<DashboardAttentionItemResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Dashboard attention items depend on the caller's current permissions and live queue state.";
}
