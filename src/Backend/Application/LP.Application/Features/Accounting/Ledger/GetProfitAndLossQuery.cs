using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

public sealed record GetProfitAndLossQuery(Guid BookId, int Year, int PeriodNumber, Guid? BranchId = null) : IRequest<AppResponse<ProfitAndLossResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Ledger balances, periods and journals change with every posting and must show the current, authoritative state.";
}
