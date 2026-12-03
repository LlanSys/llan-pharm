using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
namespace LP.Application.Features.Operations.StockAuthority;

public sealed record GetStockBudgetReturnsQuery(int Page = 0) : IRequest<AppResponse<PageResponse<StockBudgetReturnResponse>>>, ICachableRequest
{
    public string CacheGroup => "stock-authority";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
