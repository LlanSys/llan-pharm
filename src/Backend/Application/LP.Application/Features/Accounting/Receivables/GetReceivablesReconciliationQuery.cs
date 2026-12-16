using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetReceivablesReconciliationQuery(Guid BookId, DateOnly AsAt)
    : IRequest<AppResponse<ReceivablesReconciliationResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A reconciliation compares the subledger and the ledger as they are now.";
}
