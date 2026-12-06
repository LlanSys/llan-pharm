using MediatR;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LP.Application.Contracts.Interfaces.Common;
namespace LP.Application.Features.ControlPlane.Modules;
public sealed record GetModuleCatalogueQuery(string ModuleKey) : IRequest<AppResponse<IReadOnlyList<CatalogueEntryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Module catalogue, flag and entitlement edits made by operators must show immediately; stale data could expose or hide modules.";
}
