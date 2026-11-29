using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Modules;
public sealed record GetModuleFlagsQuery(string ModuleKey) : IRequest<AppResponse<IReadOnlyList<ModuleFlagResponse>>>, ICachableRequest
{
    public string CacheGroup => "module-catalogue";
    public string Discriminator => "GetModuleFlagsQuery";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
