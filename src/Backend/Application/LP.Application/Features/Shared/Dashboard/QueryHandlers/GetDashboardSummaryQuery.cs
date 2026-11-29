using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.Dashboard.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using LP.SharedKernel.Extensions;

namespace LP.Application.Features.Shared.Dashboard.QueryHandlers;


public record GetDashboardSummaryQuery(string UserId, string? RoleScope = null) : IRequest<AppResponse<DashboardSummaryResponse>>, ICachableRequest

{
    public string CacheGroup => "dashboard";
    public string Discriminator => CacheKeys.Discriminator(new { RoleScope });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}
