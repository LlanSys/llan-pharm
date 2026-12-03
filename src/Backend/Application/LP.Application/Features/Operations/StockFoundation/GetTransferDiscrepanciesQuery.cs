using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;

public sealed record GetTransferDiscrepanciesQuery(Guid TransferId, int Page) : IRequest<AppResponse<PageResponse<TransferDiscrepancyResponse>>>, ICachableRequest
{
    public string CacheGroup => "stock-foundation";
    public string Discriminator => "GetTransferDiscrepancies";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
