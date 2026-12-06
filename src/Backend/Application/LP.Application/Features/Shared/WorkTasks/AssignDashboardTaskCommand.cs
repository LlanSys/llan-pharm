using LP.Application.Contracts.Interfaces.Common;
using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.WorkTasks;

public sealed record AssignDashboardTaskCommand(AssignDashboardTaskRequest Request, bool CanAssignOthers) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
