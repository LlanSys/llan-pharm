using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Modules;
public sealed record GetModulesQuery : IRequest<AppResponse<IReadOnlyList<ModuleResponse>>>, ICachableRequest
{
    public string CacheGroup => "modules";
    public string Discriminator => "all";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
