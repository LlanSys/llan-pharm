using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetAgedReceivablesQuery(Guid BookId, DateOnly AsAt) : IRequest<AppResponse<AgedReceivablesResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Open invoices and allocations change with every posting and must show the current state.";
}
