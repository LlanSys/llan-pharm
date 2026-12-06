using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.WorkTasks;

public sealed record GetTaskAssigneesQuery(DashboardTaskKey Task, string? Search) : IRequest<AppResponse<IReadOnlyList<DashboardTaskAssigneeResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Task assignment and history change with every claim and resolution and must show current state.";
}
