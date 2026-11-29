using LP.Application.Contracts.Interfaces.Common;
using System.Collections.Generic;
using System; using LP.SharedKernel.Dtos.Common; using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos; using MediatR;  using LP.Application.Contracts.Interfaces.Common; using System.Collections.Generic;  namespace LP.Application.Features.ControlPlane.Tenants.Commands;  public record UpdateTenantCommand(Guid Id, UpdateTenantRequest Request) : IRequest<AppResponse<TenantResponse>>, ICacheInvalidatorRequest {     public IEnumerable<string> CacheGroups => ["tenants"];     public string? CacheUserId => null; }
