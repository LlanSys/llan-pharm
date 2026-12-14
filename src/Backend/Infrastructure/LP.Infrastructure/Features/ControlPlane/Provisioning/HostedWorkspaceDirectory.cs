using LP.Application.Features.ControlPlane.Tenants.Contracts;
using LP.Domain.Features.ControlPlane.Contracts;
using LP.Domain.Features.ControlPlane.Tenants.Enums;
using LP.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LP.Infrastructure.Features.ControlPlane.Provisioning;

/// <summary>Active, provisioned workspaces on this stamp: the same rule the administrator access sweep uses.</summary>
internal sealed class HostedWorkspaceDirectory(IControlPlaneUnitOfWork plane, IOptions<OrgSettings> hostSettings) : IHostedWorkspaceDirectory
{
    public async Task<IReadOnlyList<Guid>> ListActiveWorkspacesAsync(CancellationToken cancellationToken)
    {
        var stamp = hostSettings.Value.DeploymentStampId;
        return await plane.Tenants.ListAsync(query => query
            .Where(tenant => tenant.Status == TenantStatus.Active && tenant.WorkspaceVersion > 0
                && (!stamp.HasValue || tenant.DeploymentStampId == stamp))
            .Select(tenant => tenant.Id), cancellationToken).ConfigureAwait(false);
    }
}
