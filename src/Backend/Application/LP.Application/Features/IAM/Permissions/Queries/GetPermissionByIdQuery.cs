using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Permissions.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.Permissions.Queries;


public sealed record GetPermissionByIdQuery(Guid Id, string UserId) : IRequest<AppResponse<PermissionResponse>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "permissions";

    public string Discriminator => CacheKeys.Entity("permissions", Id.ToString());

    public string? CacheUserId => null;

    public bool IsVersioned => true;
}
