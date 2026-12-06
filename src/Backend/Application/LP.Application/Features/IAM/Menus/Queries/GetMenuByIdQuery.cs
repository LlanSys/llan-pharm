using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Features.IAM.Menus.Mappings;
using LP.Application.Utilities;
using LP.Domain.Features.IAM.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Menus.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LP.Application.Features.IAM.Menus.Queries;


public sealed record GetMenuByIdQuery(Guid Id, string UserId) : IRequest<AppResponse<MenuResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Menu administration must show current menu configuration, which is edited and re-read immediately.";
}
