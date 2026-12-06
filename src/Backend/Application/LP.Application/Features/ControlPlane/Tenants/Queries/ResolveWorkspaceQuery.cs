using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Tenants.Queries;
public sealed record ResolveWorkspaceQuery(string? Identifier, Guid? TenantId) : IRequest<AppResponse<WorkspaceInfoResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Workspace resolution gates sign-in and tenant routing; it must reflect current tenant status and bindings.";
}
