using MediatR;
using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record GetFormulationsQuery(int Page = 0) : IRequest<AppResponse<PageResponse<FormulationResponse>>>, ICachableRequest
{
    public string CacheGroup => "stock-foundation";
    public string Discriminator => "GetFormulations";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
