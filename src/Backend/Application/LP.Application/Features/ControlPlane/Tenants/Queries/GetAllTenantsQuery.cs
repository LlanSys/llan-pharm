using System;
using System.Collections.Generic;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using MediatR;

namespace LP.Application.Features.ControlPlane.Tenants.Queries;

public record GetAllTenantsQuery : IRequest<AppResponse<List<TenantResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Operator configuration must reflect approvals and entitlement edits immediately.";
}
