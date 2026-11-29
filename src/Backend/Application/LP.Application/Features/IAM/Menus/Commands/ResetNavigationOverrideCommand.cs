using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.Application.Contracts.Interfaces.Common;
using LP.Application.Utilities;
namespace LP.Application.Features.IAM.Menus.Commands;
public sealed record ResetNavigationOverrideCommand(string PageKey) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("menus")];
}
