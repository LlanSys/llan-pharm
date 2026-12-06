using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Permissions.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.Permissions.Queries;


public sealed record GetPermissionByIdQuery(Guid Id, string UserId) : IRequest<AppResponse<PermissionResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Permissions and role grants are security-sensitive and must show current state.";



}
