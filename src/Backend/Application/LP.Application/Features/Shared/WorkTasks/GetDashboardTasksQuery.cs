using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.WorkTasks;

public sealed record GetDashboardTasksQuery(string Kind, string Queue, int Page, int PageSize, bool CanAssignOthers) : IRequest<AppResponse<DashboardTaskPageResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Task assignment and history change with every claim and resolution and must show current state.";
}
