using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetCustomerReceiptsQuery(Guid BookId, Guid? CustomerId, string? Status)
    : IRequest<AppResponse<IReadOnlyList<CustomerReceiptResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Receipts and what is left of them change with every posting and must show the current state.";
}
