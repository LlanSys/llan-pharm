using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using LP.Domain.Features.ControlPlane.Contracts;
using LP.Persistence.Features.IAM.DataContext;
using LP.SharedKernel.Features.ControlPlane;
using LP.SharedKernel.Features.ControlPlane.Demo;
using Microsoft.Extensions.Options;
using LP.Domain.Features.ControlPlane.Tenants.Enums;
using LP.Infrastructure.Configuration;
namespace LP.Api.Middleware;

internal sealed class DemoWorkspaceMiddleware(RequestDelegate next, IOptions<OrgSettings> settings)
{
    public async Task InvokeAsync(HttpContext context, IamDBContext iam, IControlPlaneUnitOfWork controlPlane)
    {
        var requestedTenant = context.User.FindFirstValue("tenant_id") ?? context.Request.Headers[settings.Value.HeaderName].FirstOrDefault() ?? settings.Value.DefaultTenantId.ToString();
        if (requestedTenant != DemoWorkspace.TenantId.ToString())
        { await next(context).ConfigureAwait(false); return; }
        var actorId = context.User.FindFirstValue("demo_actor_id");
        var isDemo = context.User.HasClaim("demo_workspace", "true");
        var actor = actorId is null ? null : await iam.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(user => user.Id == actorId && user.IsActive && !user.IsDeleted, context.RequestAborted).ConfigureAwait(false);
        var active = await controlPlane.Tenants.AnyAsync(tenant => tenant.Id == DemoWorkspace.TenantId && tenant.IsDemo && tenant.Status == TenantStatus.Active, context.RequestAborted).ConfigureAwait(false);
        var staff = actor is not null && await iam.UserClaims.AnyAsync(claim => claim.UserId == actor.Id && claim.ClaimType == PlatformAccess.StaffClaim && claim.ClaimValue == "true", context.RequestAborted).ConfigureAwait(false);
        staff = staff && actor!.TwoFactorEnabled && await iam.UserClaims.AnyAsync(claim => claim.UserId == actor.Id && claim.ClaimType == "permission" && claim.ClaimValue == PlatformPermissions.EnterDemo, context.RequestAborted).ConfigureAwait(false);
        if (!isDemo || !active || !staff)
        { context.Response.StatusCode = 403; await context.Response.WriteAsJsonAsync(new { message = "The demo session is no longer available." }, context.RequestAborted).ConfigureAwait(false); return; }
        var requestPath = context.Request.Path.Value ?? string.Empty;
        if (context.User.HasClaim("demo_readonly", "true") && !HttpMethods.IsGet(context.Request.Method)
            && !requestPath.EndsWith("/logout", StringComparison.OrdinalIgnoreCase) && !requestPath.EndsWith("/refresh-token", StringComparison.OrdinalIgnoreCase))
        { context.Response.StatusCode = 403; await context.Response.WriteAsJsonAsync(new { message = "This demo session is read-only." }, context.RequestAborted).ConfigureAwait(false); return; }
        // Until sandbox adapters are certified, demo cannot initiate outbound payment or invitation operations.
        var path = context.Request.Path.Value ?? string.Empty;
        if (!HttpMethods.IsGet(context.Request.Method) && (path.Contains("/payments", StringComparison.OrdinalIgnoreCase) || path.Contains("/invite", StringComparison.OrdinalIgnoreCase)))
        { context.Response.StatusCode = 403; await context.Response.WriteAsJsonAsync(new { message = "This demo does not initiate payments or send invitations." }, context.RequestAborted).ConfigureAwait(false); return; }
        context.Items["TrustedWorkspaceProxy"] = true;

        if (PlatformAccess.HasMfa(context.User))
        {
            // The entering administrator was checked above on this request: active platform staff with an enrolled
            // authenticator. A demo session that carries their MFA proof counts as enrolled, so MFA-gated screens can be shown
            // on the demo's fictional data. Nothing is enrolled on the demo identity itself.
            var claims = context.User.Claims.Where(claim => claim.Type != "mfa_enrolled").Append(new Claim("mfa_enrolled", "true"));
            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, context.User.Identity!.AuthenticationType, ClaimTypes.Name, ClaimTypes.Role));
        }

        await next(context).ConfigureAwait(false);
    }
}
