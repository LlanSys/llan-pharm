using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Assets;

public sealed record GetAssetDisposalsQuery(Guid BookId, string? Status) : IRequest<AppResponse<IReadOnlyList<AssetDisposalResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The register changes with every depreciation run and disposal and must show the current state.";
}
