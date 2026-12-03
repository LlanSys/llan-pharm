using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Domain.Shared.Contracts.Common;
namespace LP.Tests.Integration.ControlPlane;

public sealed partial class PlatformIamSignInTests
{
    [Fact]
    [Trait("Category", "ProfessionalAcceptance")]
    public async Task ProfessionalApiRechecksRealRolePermissionOnExistingPasswordMfaSession()
    {
        using var app = CreateHost();
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        var identity = await CreateIdentityAsync(app, tenant, "ProfessionalAuthority", false, "professional.access,professional.release");
        using var client = Bearer(app, await SignInWithAuthenticatorAsync(app, tenant, identity.Name, false));
        var route = "/api/v1/operations/professional-access/branches/" + Guid.CreateVersion7().ToString("D") + "/assess-release";
        // This tenant has no professional branch policy: the domain decision is denied, while the current authenticated action is allowed through the API boundary.
        using var before = await client.PostAsync(route, null);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
            var role = await roles.FindByIdAsync(identity.RoleId);
            Assert.True((await roles.RemoveClaimAsync(role!, new Claim("permission", "professional.release"))).Succeeded);
        }
        using var after = await client.PostAsync(route, null);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
        using var stillOwn = await client.GetAsync("/api/v1/operations/professional-access/my-credentials");
        Assert.Equal(HttpStatusCode.OK, stillOwn.StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = await users.FindByIdAsync(identity.UserId);
            user!.IsActive = false;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }
        using var deactivated = await client.GetAsync("/api/v1/operations/professional-access/my-credentials");
        Assert.Equal(HttpStatusCode.Unauthorized, deactivated.StatusCode);
    }
    [Fact]
    [Trait("Category", "ProfessionalAcceptance")]
    public async Task AdministratorRoleLabelDoesNotGrantProfessionalApiPermission()
    {
        using var app = CreateHost();
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        var identity = await CreateIdentityAsync(app, tenant, "AdministratorLabel", false, "");
        using var client = Bearer(app, await SignInWithAuthenticatorAsync(app, tenant, identity.Name, false));
        using var response = await client.PostAsync("/api/v1/operations/professional-access/branches/" + Guid.CreateVersion7().ToString("D") + "/assess-review", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
