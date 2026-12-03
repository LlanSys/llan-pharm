using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record GetPacksQuery(Guid? ProductId = null, int Page = 0, bool IncludeEnded = false) : IRequest<AppResponse<PageResponse<PackResponse>>>, ICachableRequest
{
    public string CacheGroup => "stock-foundation";
    public string Discriminator => "GetPacks";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
