using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Receivables;

public sealed record GetCustomersQuery(Guid BookId) : IRequest<AppResponse<IReadOnlyList<CustomerResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Customer balances change with every posting and must show the current state.";
}
