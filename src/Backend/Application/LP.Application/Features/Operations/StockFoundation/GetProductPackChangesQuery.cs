using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed record GetProductPackChangesQuery(Guid PackId, int Page)
    : IRequest<AppResponse<PageResponse<ProductPackChangeResponse>>>, ICachableRequest
{
    public string CacheGroup => "stock-foundation";
    public string Discriminator => GetType().Name;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
