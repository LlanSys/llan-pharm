using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Payables;

public sealed record GetSupplierStatementQuery(Guid SupplierId, DateOnly From, DateOnly To) : IRequest<AppResponse<SupplierStatementResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Supplier balances, open invoices and allocations change with every posting and must show the current state.";
}
