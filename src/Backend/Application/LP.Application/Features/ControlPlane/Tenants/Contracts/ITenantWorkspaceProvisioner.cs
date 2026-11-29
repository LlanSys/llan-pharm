using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LP.Application.Features.ControlPlane.Tenants.Contracts;
public interface ITenantWorkspaceProvisioner
{
    Task<AppResponse<WorkspaceSetupResponse>> InitializeAsync(Guid tenantId, InitializeWorkspaceRequest? administrator, string actorId, CancellationToken cancellationToken);
    Task<AppResponse<WorkspaceSetupResponse>> GetStatusAsync(Guid tenantId, CancellationToken cancellationToken);
}
