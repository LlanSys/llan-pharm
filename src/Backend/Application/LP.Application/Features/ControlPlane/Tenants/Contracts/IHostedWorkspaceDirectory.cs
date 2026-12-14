namespace LP.Application.Features.ControlPlane.Tenants.Contracts;

/// <summary>
/// The active workspaces this deployment stamp hosts, for background work that runs once per workspace. ControlPlane
/// owns the list; callers never read tenant records themselves.
/// </summary>
public interface IHostedWorkspaceDirectory
{
    Task<IReadOnlyList<Guid>> ListActiveWorkspacesAsync(CancellationToken cancellationToken);
}
