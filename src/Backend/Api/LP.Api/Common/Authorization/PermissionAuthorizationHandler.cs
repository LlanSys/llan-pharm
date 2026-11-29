using Microsoft.AspNetCore.Authorization;
using LP.Application.Features.ControlPlane.Modules;
using LP.SharedKernel.Features.ControlPlane;

namespace LP.Api.Common.Authorization;

internal sealed class PermissionAuthorizationHandler(IEffectiveModulePolicy policy) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (requirement.Permission.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase))
        {
            if (PlatformAccess.Can(context.User, requirement.Permission))
            {
                context.Succeed(requirement);
            }
            return;
        }

        var access = await policy.GetAsync().ConfigureAwait(false);
        if (!access.PermissionAvailable(requirement.Permission)) return;

        if (context.User.Claims.Any(claim =>
            string.Equals(claim.Type, PermissionAuthorizationConstants.ClaimType, StringComparison.OrdinalIgnoreCase)
            && string.Equals(claim.Value, requirement.Permission, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return;
    }
}
