using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Assets;

public sealed record GetAssetReconciliationQuery(Guid BookId, DateOnly AsAt) : IRequest<AppResponse<AssetReconciliationResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A reconciliation compares the register and the ledger as they are now.";
}
