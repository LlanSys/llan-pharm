using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetAdminUsersQuery(AdminUserSearchRequest SearchRequest)
    : IRequest<AppResponse<PagedResponse<AdminUserListResponse, string>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Account status, lockout and access are security-sensitive and must show current state.";
}
