using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>BeforeYearEndClose leaves out the closing journal of the report's own year, so income and expenses still show.</summary>
public sealed record GetTrialBalanceQuery(Guid BookId, DateOnly From, DateOnly To, Guid? BranchId = null, bool BeforeYearEndClose = false) : IRequest<AppResponse<TrialBalanceResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Ledger balances, periods and journals change with every posting and must show the current, authoritative state.";
}
