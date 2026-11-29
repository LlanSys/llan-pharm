using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LP.Application.Features.ControlPlane.Tenants.Commands;

public sealed record SaveTenantFrontendAddressCommand(Guid Id, SaveTenantFrontendAddressRequest Request) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("tenants")];
}
