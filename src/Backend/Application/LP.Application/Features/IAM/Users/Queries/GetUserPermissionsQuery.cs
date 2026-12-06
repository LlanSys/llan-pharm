using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetUserPermissionsQuery(string UserId, string RequestedBy)
    : IRequest<AppResponse<UserPermissionsResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "User permission grants are security-sensitive and must show current state.";
}
