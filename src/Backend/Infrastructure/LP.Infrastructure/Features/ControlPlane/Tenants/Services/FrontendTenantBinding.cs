using Microsoft.AspNetCore.Http;
using LP.Application.Features.ControlPlane.Tenants.Contracts;
using LP.Infrastructure.Middleware;
namespace LP.Infrastructure.Features.ControlPlane.Tenants.Services;

internal sealed class FrontendTenantBinding(IHttpContextAccessor accessor) : IFrontendTenantBinding
{
    public Guid? TenantId => accessor.HttpContext?.Items[TenantResolutionMiddleware.FrontendTenantItem] as Guid?;
}
