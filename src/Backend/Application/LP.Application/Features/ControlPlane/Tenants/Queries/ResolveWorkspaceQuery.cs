using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Tenants.Queries;
public sealed record ResolveWorkspaceQuery(string? Identifier, Guid? TenantId) : IRequest<AppResponse<WorkspaceInfoResponse>>, ICachableRequest
{
    public string CacheGroup => "public-workspace-routing";
    public string Discriminator => Identifier ?? TenantId?.ToString() ?? "default";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
