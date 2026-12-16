using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetCustomerStatementQuery(Guid CustomerId, DateOnly From, DateOnly To)
    : IRequest<AppResponse<CustomerStatementResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A statement must include every posting up to now.";
}
