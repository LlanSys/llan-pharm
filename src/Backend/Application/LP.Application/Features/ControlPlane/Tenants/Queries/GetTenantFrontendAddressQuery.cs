using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.Domain.Features.ControlPlane.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LP.Application.Features.ControlPlane.Tenants.Queries;

public sealed record GetTenantFrontendAddressQuery(Guid Id) : IRequest<AppResponse<TenantFrontendAddressResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Workspace routing and sign-in bind to the tenant's registered origin; a stale address could send a user to the wrong workspace.";
}
internal sealed class GetTenantFrontendAddressHandler(IControlPlaneUnitOfWork unit) : IRequestHandler<GetTenantFrontendAddressQuery, AppResponse<TenantFrontendAddressResponse>>
{
    public async Task<AppResponse<TenantFrontendAddressResponse>> Handle(GetTenantFrontendAddressQuery request, CancellationToken ct)
    {
        var tenant = await unit.Tenants.FindByIdAsync(request.Id, ct).ConfigureAwait(false);
        return tenant is null ? AppResponses.NotFound<TenantFrontendAddressResponse>("Tenant not found.")
            : AppResponses.Success(new TenantFrontendAddressResponse(tenant.DedicatedFrontendOrigin, Convert.ToBase64String(tenant.RowVersion)));
    }
}
