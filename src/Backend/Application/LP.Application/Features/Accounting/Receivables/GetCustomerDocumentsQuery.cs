using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetCustomerDocumentsQuery(Guid BookId, Guid? CustomerId, string? Kind, bool OpenOnly)
    : IRequest<AppResponse<IReadOnlyList<CustomerDocumentResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "What is open on an invoice changes with every posting and must show the current state.";
}
