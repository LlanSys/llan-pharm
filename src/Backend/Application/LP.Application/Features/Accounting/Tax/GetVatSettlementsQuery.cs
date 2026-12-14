using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Tax;

public sealed record GetVatSettlementsQuery(Guid BookId) : IRequest<AppResponse<IReadOnlyList<VatSettlementResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Tax codes, classifications and VAT balances change with configuration and every posting and must show the current state.";
}
