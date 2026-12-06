using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetAdminRolesQuery : IRequest<AppResponse<IReadOnlyList<AdminRoleListResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Role definitions are security-sensitive and must show current state.";
}
