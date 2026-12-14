using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Tax;

public sealed record GetTaxQuoteQuery(Guid BookId, Guid? ProductId, Guid? TaxCodeId, DateOnly Date, decimal Amount, string Direction) : IRequest<AppResponse<TaxQuoteResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Tax codes, classifications and VAT balances change with configuration and every posting and must show the current state.";
}
