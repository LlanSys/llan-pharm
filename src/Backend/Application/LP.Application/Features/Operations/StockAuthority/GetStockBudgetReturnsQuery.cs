using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed record GetStockBudgetReturnsQuery(int Page = 0) : IRequest<AppResponse<PageResponse<StockBudgetReturnResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Signed stock budgets, allocations and authority windows gate offline spending; they must show current state.";
}
