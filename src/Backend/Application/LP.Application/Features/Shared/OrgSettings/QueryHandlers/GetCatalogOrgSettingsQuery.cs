using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.OrgSettings.Dtos;
namespace LP.Application.Features.Shared.OrgSettings.QueryHandlers;
public sealed record GetCatalogOrgSettingsQuery : IRequest<AppResponse<IReadOnlyList<CatalogOrgSettingResponse>>>, ICachableRequest
{
    public string CacheGroup => "tenant-settings";
    public string Discriminator => "catalogue-v1";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
