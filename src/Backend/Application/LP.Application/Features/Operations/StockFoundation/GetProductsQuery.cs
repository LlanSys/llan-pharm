using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record GetProductsQuery(string Search = "", int Page = 0) : IRequest<AppResponse<PageResponse<ProductResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Stock, catalogue and transfer data changes with every inventory write and background reconciliation; it must show current state.";
}
