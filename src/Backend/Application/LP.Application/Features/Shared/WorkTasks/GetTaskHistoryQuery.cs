using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.WorkTasks;

public sealed record GetTaskHistoryQuery(DashboardTaskKey Task) : IRequest<AppResponse<IReadOnlyList<DashboardTaskHistoryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Task assignment and history change with every claim and resolution and must show current state.";
}
