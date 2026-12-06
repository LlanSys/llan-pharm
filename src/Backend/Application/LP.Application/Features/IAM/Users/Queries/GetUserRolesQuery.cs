using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetUserRolesQuery(string UserId, string RequestedBy)
    : IRequest<AppResponse<UserRolesResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "User role assignments are security-sensitive and must show current state.";
}
