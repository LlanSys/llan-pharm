using System.Collections.ObjectModel;
using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Menus.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.Domain.Features.IAM.Menus.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Menus.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.Menus.Queries;


public sealed record SearchMenusQuery(MenuSearchRequest SearchRequest, string UserId)
    : IRequest<AppResponse<PagedResponse<MenuResponse, Guid>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "menus";
    public string Discriminator => CacheKeys.Discriminator(SearchRequest);
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
