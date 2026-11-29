using LP.Application.Contracts.Interfaces.Common;
using System.Collections.Generic;
using System; using LP.Application.Contracts.Interfaces.Common; using LP.SharedKernel.Dtos.Common; using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos; using MediatR;  namespace LP.Application.Features.ControlPlane.Tenants.Commands;  public record RemoveTenantModuleCommand(Guid TenantId, RemoveTenantModuleRequest Request) : IRequest<AppResponse<TenantResponse>>, ICacheInvalidatorRequest
{
    public IEnumerable<string> CacheGroups => ["tenants"];
    public string? CacheUserId => null;
}
