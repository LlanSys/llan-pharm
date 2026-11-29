using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.WorkTasks;

public sealed record GetDashboardTasksQuery(string Kind, string Queue, int Page, int PageSize, bool CanAssignOthers) : IRequest<AppResponse<DashboardTaskPageResponse>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "work-tasks";
    public string Discriminator => "live-actor";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
}
