using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Cash;

public sealed record GetCashTransactionsQuery(Guid BookId, Guid? CashAccountId, string? Status) : IRequest<AppResponse<IReadOnlyList<CashTransactionResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Balances, statement lines and matches change with every posting and must show the current state.";
}
