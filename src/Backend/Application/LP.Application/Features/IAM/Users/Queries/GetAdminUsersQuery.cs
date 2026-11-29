using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetAdminUsersQuery(AdminUserSearchRequest SearchRequest)
    : IRequest<AppResponse<PagedResponse<AdminUserListResponse, string>>>, ICachableRequest
{
    public string CacheGroup => "iam-admin";
    public string Discriminator => CacheKeys.Discriminator(SearchRequest);
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
