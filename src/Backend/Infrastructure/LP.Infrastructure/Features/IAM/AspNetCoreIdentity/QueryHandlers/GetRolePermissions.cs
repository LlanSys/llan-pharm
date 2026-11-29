using LP.Application.Features.IAM.Permissions.Queries;
using LP.Domain.Features.IAM.Users.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using LP.Application.Features.ControlPlane.Modules;

namespace LP.Infrastructure.Features.IAM.AspNetCoreIdentity.QueryHandlers;

internal sealed class GetRolePermissions(RoleManager<AppRole> roleManager, IEffectiveModulePolicy policy)
    : IRequestHandler<GetRolePermissionsQuery, AppResponse<RolePermissionsResponse>>
{
    public async Task<AppResponse<RolePermissionsResponse>> Handle(GetRolePermissionsQuery request, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(request.RoleId).ConfigureAwait(false);
        if (role is null)
        {
            return AppResponses.Failure<RolePermissionsResponse>("Role not found.");
        }

        var access = await policy.GetAsync(cancellationToken).ConfigureAwait(false);
        var permissionKeys = (await roleManager.GetClaimsAsync(role).ConfigureAwait(false))
            .Where(static claim => claim.Type == "permission")
            .Select(static claim => claim.Value)
            .Where(access.PermissionAvailable)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return AppResponses.Success(
            "Role permissions loaded.",
            new RolePermissionsResponse(role.Id, role.Name ?? string.Empty, permissionKeys));
    }
}
