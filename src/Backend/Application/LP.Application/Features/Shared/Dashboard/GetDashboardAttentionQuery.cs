using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard;

namespace LP.Application.Features.Shared.Dashboard;

public sealed record GetDashboardAttentionQuery(DashboardAttentionAccess Access)
    : IRequest<AppResponse<IReadOnlyList<DashboardAttentionItemResponse>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "dashboard-attention";
    public string Discriminator => "current-actor";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
}
