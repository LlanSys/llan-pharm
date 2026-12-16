using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetSourcePostingsQuery(Guid BookId, string Status, int Page) : IRequest<AppResponse<LedgerPage<SourcePostingResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The posting queue changes with every run and must show the current state.";
}
