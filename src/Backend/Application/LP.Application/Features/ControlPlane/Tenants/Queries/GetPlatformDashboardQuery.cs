using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;

namespace LP.Application.Features.ControlPlane.Tenants.Queries;

public sealed record GetPlatformDashboardQuery(bool IncludeInvitations)
    : IRequest<AppResponse<PlatformDashboardResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Platform counts are operator-facing and must reflect tenant lifecycle changes immediately.";
}
