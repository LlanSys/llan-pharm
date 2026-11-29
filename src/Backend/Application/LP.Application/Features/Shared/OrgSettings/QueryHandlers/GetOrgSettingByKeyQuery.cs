using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Shared.OrgSettings.Dtos;
using MediatR;

namespace LP.Application.Features.Shared.OrgSettings.QueryHandlers;

public record GetOrgSettingByKeyQuery(string Key)
    : IRequest<AppResponse<OrgSettingResponse>>, ICachableRequest
{
    public string CacheGroup => "tenant-settings";
    public string Discriminator => Key;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
