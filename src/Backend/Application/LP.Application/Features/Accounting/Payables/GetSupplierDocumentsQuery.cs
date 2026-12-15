using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Payables;

public sealed record GetSupplierDocumentsQuery(Guid BookId, Guid? SupplierId, string? Kind, string? Status) : IRequest<AppResponse<IReadOnlyList<SupplierDocumentResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Supplier balances, open invoices and allocations change with every posting and must show the current state.";
}
