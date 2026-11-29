using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LP.Application.Features.IAM.Users.Queries;

public sealed record GetUserPermissionsQuery(string UserId, string RequestedBy)
    : IRequest<AppResponse<UserPermissionsResponse>>, ICachableRequest
{
    public string CacheGroup => "iam-admin";
    public string Discriminator => CacheKeys.Entity("user-permissions", UserId);
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
