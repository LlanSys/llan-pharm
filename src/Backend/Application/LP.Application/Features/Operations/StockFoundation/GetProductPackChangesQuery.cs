using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed record GetProductPackChangesQuery(Guid PackId, int Page)
    : IRequest<AppResponse<PageResponse<ProductPackChangeResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Stock, catalogue and transfer data changes with every inventory write and background reconciliation; it must show current state.";
}
