using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Stock;

public sealed record GetStockValuationQuery(Guid BookId, Guid? BranchId = null) : IRequest<AppResponse<StockValuationResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Stock postings and valuations change with every committed stock occurrence and must show the current state.";
}
