using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Stock;
using LP.Application.Features.Accounting.Tax;
using LP.Application.Features.IAM.Users.Contracts.Interfaces;
using LP.Domain.Features.Accounting.Contracts;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler(
    IAccountingUnitOfWork unit,
    IOperationsDirectory directory,
    IStockLedgerFeed stockFeed,
    ICurrentTenantProvider tenant,
    ICurrentActorProvider actor,
    IAccountDisplayNames accountNames,
    TimeProvider clock) :
    IRequestHandler<GetLegalOwnerOptionsQuery, AppResponse<IReadOnlyList<LegalOwnerOptionResponse>>>,
    IRequestHandler<GetBooksQuery, AppResponse<IReadOnlyList<BookResponse>>>,
    IRequestHandler<GetBranchOptionsQuery, AppResponse<IReadOnlyList<BranchOptionResponse>>>,
    IRequestHandler<CreateBookCommand, AppResponse<Guid>>,
    IRequestHandler<GetAccountsQuery, AppResponse<IReadOnlyList<AccountResponse>>>,
    IRequestHandler<CreateAccountCommand, AppResponse<Guid>>,
    IRequestHandler<UpdateAccountCommand, AppResponse<Guid>>,
    IRequestHandler<GetPostingRolesQuery, AppResponse<IReadOnlyList<PostingRoleResponse>>>,
    IRequestHandler<CompletePostingRolesCommand, AppResponse<PostingRoleTemplateResponse>>,
    IRequestHandler<SetPostingRoleCommand, AppResponse<Guid>>,
    IRequestHandler<GetPeriodsQuery, AppResponse<IReadOnlyList<PeriodResponse>>>,
    IRequestHandler<OpenFiscalYearCommand, AppResponse<Guid>>,
    IRequestHandler<ClosePeriodCommand, AppResponse<Guid>>,
    IRequestHandler<ReopenPeriodCommand, AppResponse<Guid>>,
    IRequestHandler<GetJournalsQuery, AppResponse<LedgerPage<JournalSummaryResponse>>>,
    IRequestHandler<GetJournalQuery, AppResponse<JournalResponse>>,
    IRequestHandler<CreateJournalCommand, AppResponse<Guid>>,
    IRequestHandler<PostJournalCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardJournalCommand, AppResponse<Guid>>,
    IRequestHandler<ReverseJournalCommand, AppResponse<Guid>>,
    IRequestHandler<GetTrialBalanceQuery, AppResponse<TrialBalanceResponse>>,
    IRequestHandler<GetAccountLedgerQuery, AppResponse<AccountLedgerResponse>>,
    IRequestHandler<SubmitPostingCommand, AppResponse<Guid>>,
    IRequestHandler<ProcessStockPostingsCommand, AppResponse<StockPostingRunResponse>>,
    IRequestHandler<SupplyStockCostCommand, AppResponse<Guid>>,
    IRequestHandler<GetStockPostingsQuery, AppResponse<LedgerPage<StockPostingResponse>>>,
    IRequestHandler<GetStockValuationQuery, AppResponse<StockValuationResponse>>,
    IRequestHandler<GetWriteDownsQuery, AppResponse<IReadOnlyList<WriteDownResponse>>>,
    IRequestHandler<CreateWriteDownCommand, AppResponse<Guid>>,
    IRequestHandler<PostWriteDownCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardWriteDownCommand, AppResponse<Guid>>,
    IRequestHandler<GetTaxCodesQuery, AppResponse<IReadOnlyList<TaxCodeResponse>>>,
    IRequestHandler<ApplyKenyaTaxTemplateCommand, AppResponse<int>>,
    IRequestHandler<CreateTaxCodeCommand, AppResponse<Guid>>,
    IRequestHandler<UpdateTaxCodeCommand, AppResponse<Guid>>,
    IRequestHandler<AddTaxRateCommand, AppResponse<Guid>>,
    IRequestHandler<ConfirmKraMappingCommand, AppResponse<Guid>>,
    IRequestHandler<GetProductTaxQuery, AppResponse<IReadOnlyList<ProductTaxResponse>>>,
    IRequestHandler<SetProductTaxCommand, AppResponse<Guid>>,
    IRequestHandler<GetTaxQuoteQuery, AppResponse<TaxQuoteResponse>>,
    IRequestHandler<GetVatSummaryQuery, AppResponse<VatSummaryResponse>>,
    IRequestHandler<GetVatSettlementsQuery, AppResponse<IReadOnlyList<VatSettlementResponse>>>,
    IRequestHandler<PrepareVatSettlementCommand, AppResponse<Guid>>,
    IRequestHandler<PostVatSettlementCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardVatSettlementCommand, AppResponse<Guid>>,
    IRequestHandler<GetVatAdjustmentsQuery, AppResponse<IReadOnlyList<VatAdjustmentResponse>>>,
    IRequestHandler<CreateVatAdjustmentCommand, AppResponse<Guid>>,
    IRequestHandler<PostVatAdjustmentCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardVatAdjustmentCommand, AppResponse<Guid>>
{
    private const int PageSize = 50;
    private const int LedgerRowLimit = 500;

    private string Actor => actor.ActorId;
    private DateTimeOffset Now => clock.GetUtcNow();

    private static AppResponse<Guid> Fail(string message)
    {
        return AppResponses.Failure<Guid>(message);
    }

    private Task<AppResponse<Guid>> WriteAsync(Guid bookId, Func<Task<AppResponse<Guid>>> operation, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(bookId, ct).ConfigureAwait(false);
            return await operation().ConfigureAwait(false);
        }, ct);
    }

    private async Task<AppResponse<Guid>> SaveAsync(Guid id, CancellationToken ct)
    {
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        return AppResponses.Success(id);
    }

    /// <summary>Names for the people who prepared, posted or confirmed the rows about to be returned.</summary>
    private Task<IReadOnlyDictionary<string, string>> NamesAsync(IEnumerable<string?> actorIds, CancellationToken ct)
    {
        return accountNames.FindAsync(actorIds.OfType<string>(), ct);
    }

    private static string? Name(IReadOnlyDictionary<string, string> names, string? actorId)
    {
        return actorId is null ? null : names[actorId];
    }

    private Task<AccountingBook?> BookAsync(Guid bookId, CancellationToken ct)
    {
        return unit.Books.FindByIdAsync(bookId, ct);
    }

    private async Task<HashSet<Guid>> ActiveBranchesAsync(AccountingBook book, CancellationToken ct)
    {
        var branches = await directory.ListBranchesAsync(book.LegalOwnerId, ct).ConfigureAwait(false);
        return branches.Where(branch => branch.IsActive).Select(branch => branch.Id).ToHashSet();
    }

    /// <summary>Checks every line against its account and branch. Manual journals may not touch control accounts.</summary>
    private static string? LineError(IReadOnlyList<(Guid AccountId, Guid? BranchId)> lines,
        IReadOnlyDictionary<Guid, LedgerAccount> accounts, HashSet<Guid> branches, bool manual)
    {
        foreach (var line in lines)
        {
            if (!accounts.TryGetValue(line.AccountId, out var account))
            {
                return "Each line needs an account of this set of books.";
            }

            if (!account.AcceptsPostings)
            {
                return $"Account {account.Code} does not accept postings. Choose an active account that is not a header.";
            }

            if (manual && account.IsControl)
            {
                return $"Account {account.Code} is a control account. Only its subledger can post to it.";
            }

            if (account.RequiresBranch && !line.BranchId.HasValue)
            {
                return $"Account {account.Code} needs a branch on every line.";
            }

            if (line.BranchId.HasValue && !branches.Contains(line.BranchId.Value))
            {
                return "Choose an active branch of this legal owner.";
            }
        }

        return null;
    }

    private async Task<Dictionary<Guid, LedgerAccount>> AccountsAsync(Guid bookId, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var keys = ids.Distinct().ToArray();
        var rows = await unit.Accounts.ListAsync(query => query.Where(account => account.BookId == bookId && keys.Contains(account.Id)), ct)
            .ConfigureAwait(false);
        return rows.ToDictionary(account => account.Id);
    }

    /// <summary>
    /// Finds the period a journal posts into. A closed period refuses manual work; an automatic source posts late into the
    /// first open period after it and keeps its real transaction date.
    /// </summary>
    private async Task<PeriodChoice> ChoosePeriodAsync(Guid bookId, DateOnly date, bool adjustment, bool allowLate, CancellationToken ct)
    {
        var periods = await unit.Periods.ListAsync(query => query.Where(period => period.BookId == bookId && period.Year >= date.Year)
            .OrderBy(period => period.Year).ThenBy(period => period.Number), ct).ConfigureAwait(false);
        var target = adjustment
            ? periods.FirstOrDefault(period => period.Year == date.Year && period.IsAdjustment)
            : periods.FirstOrDefault(period => period.Contains(date));

        if (target is null)
        {
            return PeriodChoice.Refused($"Open fiscal year {date.Year} before posting into it.");
        }

        if (target.IsOpen)
        {
            return new PeriodChoice(target, adjustment ? target.EndDate : date, false, null);
        }

        if (!allowLate || adjustment)
        {
            return PeriodChoice.Refused(target.Status == PeriodStatus.Locked
                ? $"Fiscal year {target.Year} is closed. Date the journal in an open period."
                : $"Period {target.Number} of {target.Year} is closed. Reopen it or date the journal in an open period.");
        }

        var next = periods.FirstOrDefault(period => !period.IsAdjustment && period.IsOpen && period.StartDate > target.EndDate);
        return next is null
            ? PeriodChoice.Refused("No open period follows the closed period of this transaction. Open the next fiscal year.")
            : new PeriodChoice(next, next.StartDate, true, null);
    }

    private void Post(AccountingBook book, Journal journal, PeriodChoice choice)
    {
        journal.Post(book.TakeJournalNumber(Actor, Now), choice.Period!, choice.PostingDate, choice.IsLate, Actor, Now);
    }

    private sealed record PeriodChoice(FiscalPeriod? Period, DateOnly PostingDate, bool IsLate, string? Error)
    {
        public static PeriodChoice Refused(string error)
        {
            return new PeriodChoice(null, default, false, error);
        }
    }
}
