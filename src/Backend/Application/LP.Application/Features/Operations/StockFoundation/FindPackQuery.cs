using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.Application.Contracts.Interfaces.Common;
using MediatR;

namespace LP.Application.Features.Operations.StockFoundation;
public sealed record FindPackQuery(string Barcode) : IRequest<AppResponse<PackResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Stock, catalogue and transfer data changes with every inventory write and background reconciliation; it must show current state.";
}
