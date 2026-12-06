using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record GetPacksQuery(Guid? ProductId = null, int Page = 0, bool IncludeEnded = false) : IRequest<AppResponse<PageResponse<PackResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Stock, catalogue and transfer data changes with every inventory write and background reconciliation; it must show current state.";
}
