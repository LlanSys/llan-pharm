using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Menus.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Features.IAM.Menus.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Menus.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.Menus.Commands;


public sealed record UpdateMenuCommand(Guid Id, UpdateMenuRequest Request, string UserId)
    : IRequest<AppResponse<MenuResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [CacheKeys.Entity("menus", Id.ToString())];
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("menus")];
}
