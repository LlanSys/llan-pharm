using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;

namespace LP.Application.Features.ControlPlane.Tenants.Queries;

public sealed record GetPlatformDashboardQuery(bool IncludeInvitations)
    : IRequest<AppResponse<PlatformDashboardResponse>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "tenants.dashboard";
    public string Discriminator => IncludeInvitations ? "with-invitations" : "tenant-summary";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
