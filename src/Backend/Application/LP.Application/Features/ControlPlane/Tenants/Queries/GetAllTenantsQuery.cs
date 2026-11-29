using System;
using System.Collections.Generic;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using MediatR;

namespace LP.Application.Features.ControlPlane.Tenants.Queries;

public record GetAllTenantsQuery : IRequest<AppResponse<List<TenantResponse>>>, ICachableRequest
{
    public bool BypassCache => true; // Operator configuration must reflect approvals and entitlement edits immediately.
    public string CacheGroup => "tenants";
    public string Discriminator => "all";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
