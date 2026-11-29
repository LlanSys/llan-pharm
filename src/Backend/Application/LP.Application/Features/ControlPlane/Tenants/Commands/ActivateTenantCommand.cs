using LP.Application.Contracts.Interfaces.Common;
using System.Collections.Generic;
using System; using LP.SharedKernel.Dtos.Common; using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos; using MediatR;  namespace LP.Application.Features.ControlPlane.Tenants.Commands;  public record ActivateTenantCommand(Guid Id) : IRequest<AppResponse<TenantResponse>>, ICacheInvalidatorRequest
{
    public IEnumerable<string> CacheGroups => ["tenants"];
    public string? CacheUserId => null;
}
