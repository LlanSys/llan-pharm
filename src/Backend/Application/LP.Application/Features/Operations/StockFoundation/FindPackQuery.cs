using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Application.Contracts.Interfaces.Common;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record FindPackQuery(string Barcode) : IRequest<AppResponse<PackResponse>>, ICachableRequest
{
    public string CacheGroup => "stock-foundation";
    public string Discriminator => Barcode;
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
