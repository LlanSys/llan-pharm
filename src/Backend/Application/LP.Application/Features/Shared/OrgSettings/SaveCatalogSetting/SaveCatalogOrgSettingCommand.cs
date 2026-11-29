using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
using LP.SharedKernel.Dtos.Common;
namespace LP.Application.Features.Shared.OrgSettings.SaveCatalogSetting;
public sealed record SaveCatalogOrgSettingCommand(string Key, string? Value, string? Revision, bool Reset, string ActorId) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("tenant-settings")];
}
