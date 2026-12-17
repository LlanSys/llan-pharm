using System.Globalization;
using LP.Application.Features.Accounting.Cash;
using LP.Application.Features.Accounting.Payables;
using LP.Application.Features.Accounting.Receivables;
using LP.Application.Features.Accounting.Stock;
using LP.Application.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Features.Accounting.Cash.Enums;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Features.Accounting.Stock.Enums;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// Period and year-end close (M13.7). A checklist runs under the book lock, so nothing can post between the check and the close.
/// Failed checks stop the close unless someone who may override them gives a reason, which is kept with the checks that failed.
/// </summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<GetCloseChecklistQuery, AppResponse<CloseChecklistResponse>>,
    IRequestHandler<GetPeriodHistoryQuery, AppResponse<IReadOnlyList<PeriodEventResponse>>>,
    IRequestHandler<CloseFiscalYearCommand, AppResponse<Guid>>
{
    public async Task<AppResponse<CloseChecklistResponse>> Handle(GetCloseChecklistQuery request, CancellationToken ct)
    {
        var period = await unit.Periods.FirstOrDefaultAsync(item => item.Id == request.PeriodId, ct).ConfigureAwait(false);

        if (period is null)
        {
            return AppResponses.Failure<CloseChecklistResponse>("The period was not found.");
        }

        var book = await BookAsync(period.BookId, ct).ConfigureAwait(false);
        var checks = await CloseChecksAsync(book!, period, ct).ConfigureAwait(false);
        decimal? profit = null;

        if (period.IsAdjustment && period.Status != PeriodStatus.Locked)
        {
            profit = -(await ProfitBalancesAsync(book!.Id, period.EndDate, ct).ConfigureAwait(false)).Sum(item => item.Balance);
        }

        return AppResponses.Success(new CloseChecklistResponse(period.Id, period.Year, period.Number, checks.Items, checks.IsReady,
            checks.CanOverride, profit));
    }

    public async Task<AppResponse<IReadOnlyList<PeriodEventResponse>>> Handle(GetPeriodHistoryQuery request, CancellationToken ct)
    {
        if (!await unit.Periods.AnyAsync(item => item.Id == request.PeriodId, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<IReadOnlyList<PeriodEventResponse>>("The period was not found.");
        }

        var rows = await unit.PeriodEvents.ListAsync(query => query.Where(item => item.PeriodId == request.PeriodId)
            .OrderByDescending(item => item.OccurredAt).ThenByDescending(item => item.Id), ct).ConfigureAwait(false);

        var names = await NamesAsync(rows.Select(item => item.CreatedBy), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<PeriodEventResponse>>(rows.Select(item => new PeriodEventResponse(item.Kind.ToString(),
            item.OccurredAt, item.CreatedBy, names[item.CreatedBy], item.Reason, item.Exceptions?.Split('\n') ?? [])).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CloseFiscalYearCommand request, CancellationToken ct)
    {
        return WriteAsync(request.BookId, async () =>
        {
            var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);
            var located = await unit.FiscalYears.FirstOrDefaultAsync(item => item.BookId == request.BookId && item.Year == request.Year, ct)
                .ConfigureAwait(false);

            if (book is null || located is null)
            {
                return Fail("Choose a fiscal year of this set of books.");
            }

            var year = (await unit.FiscalYears.FindByIdAsync(located.Id, ct).ConfigureAwait(false))!;

            if (year.IsClosed)
            {
                return Fail($"Fiscal year {year.Year} is already closed.");
            }

            var periodIds = await unit.Periods.ListAsync(query => query.Where(item => item.FiscalYearId == year.Id).Select(item => item.Id), ct)
                .ConfigureAwait(false);

            var periods = new List<FiscalPeriod>(periodIds.Count);

            foreach (var id in periodIds)
            {
                periods.Add((await unit.Periods.FindByIdAsync(id, ct).ConfigureAwait(false))!);
            }

            var adjustments = periods.Single(item => item.IsAdjustment);
            var checks = await CloseChecksAsync(book, adjustments, ct).ConfigureAwait(false);

            if (checks.Refusal($"Fiscal year {year.Year}", request.OverrideReason) is { } refusal)
            {
                return Fail(refusal);
            }

            var closing = await PostClosingJournalAsync(book, year, adjustments, ct).ConfigureAwait(false);

            // The database refuses a journal posted into a period that is not open, so the journal is stored before the lock.
            await unit.CompleteAsync(ct).ConfigureAwait(false);

            foreach (var period in periods)
            {
                period.Lock(Actor, Now);
            }

            year.Close(closing, Actor, Now);

            // A sale or stock movement of the closed year that arrives later needs an open period to post into.
            if (!await unit.FiscalYears.AnyAsync(item => item.BookId == book.Id && item.Year == year.Year + 1, ct).ConfigureAwait(false))
            {
                await AddFiscalYearAsync(book.Id, year.Year + 1, ct).ConfigureAwait(false);
            }

            await RecordAsync(adjustments, PeriodEventKind.YearClosed, request.OverrideReason, checks, ct).ConfigureAwait(false);
            return await SaveAsync(year.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    /// <summary>
    /// Brings every income and expense account to zero, branch by branch, against retained earnings of the same branch. It is
    /// built from balances, so an account or branch that has since been made inactive still closes. Returns null when nothing is
    /// left to move.
    /// </summary>
    private async Task<Guid?> PostClosingJournalAsync(AccountingBook book, FiscalYear year, FiscalPeriod period, CancellationToken ct)
    {
        var balances = (await ProfitBalancesAsync(book.Id, year.EndDate, ct).ConfigureAwait(false)).Where(item => item.Balance != 0m).ToArray();

        if (balances.Length == 0)
        {
            return null;
        }

        var retained = (await RoleAccountAsync(book.Id, PostingRoles.RetainedEarnings, ct).ConfigureAwait(false))!.Value;
        var accounts = await AccountsAsync(book.Id, balances.Select(item => item.AccountId), ct).ConfigureAwait(false);
        var journal = new Journal(book.Id, JournalSources.YearEndClose, year.Year.ToString(CultureInfo.InvariantCulture), year.EndDate, true,
            $"Close {year.Year} income and expenses to retained earnings", Actor)
        {
            TenantId = tenant.TenantId
        };

        foreach (var branch in balances.GroupBy(item => item.BranchId).OrderBy(group => group.Key))
        {
            foreach (var item in branch.OrderBy(item => accounts[item.AccountId].Code, StringComparer.Ordinal))
            {
                journal.AddLine(item.AccountId, item.BranchId, Math.Max(-item.Balance, 0m), Math.Max(item.Balance, 0m), null);
            }

            var net = branch.Sum(item => item.Balance);

            if (net != 0m)
            {
                journal.AddLine(retained, branch.Key, Math.Max(net, 0m), Math.Max(-net, 0m), net < 0m ? "Profit for the year" : "Loss for the year");
            }
        }

        await unit.Journals.CreateAsync(journal, ct).ConfigureAwait(false);
        Post(book, journal, new PeriodChoice(period, year.EndDate, false, null));
        return journal.Id;
    }

    /// <summary>What income and expense accounts hold up to a date, debit positive. Years already closed hold nothing.</summary>
    private async Task<IReadOnlyList<ProfitBalance>> ProfitBalancesAsync(Guid bookId, DateOnly to, CancellationToken ct)
    {
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == bookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= to);

        var accounts = unit.Accounts.FindAll().Where(account => account.BookId == bookId
            && (account.Type == AccountType.Income || account.Type == AccountType.Expense)).Select(account => account.Id);

        var sums = await unit.JournalLines.ListAsync(query => query
            .Where(line => accounts.Contains(line.AccountId))
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .GroupBy(line => new { line.AccountId, line.BranchId })
            .Select(group => new { group.Key.AccountId, group.Key.BranchId, Balance = group.Sum(line => line.Debit - line.Credit) }), ct)
            .ConfigureAwait(false);

        return sums.Select(item => new ProfitBalance(item.AccountId, item.BranchId, item.Balance)).ToArray();
    }

    private async Task RecordAsync(FiscalPeriod period, PeriodEventKind kind, string? reason, CloseChecks? checks, CancellationToken ct)
    {
        var exceptions = checks?.Failed.Select(item => $"{item.Title}: {item.Detail}").ToArray() ?? [];

        // A reason is kept only when something was overridden or reopened; a clean close needs none.
        var kept = exceptions.Length > 0 || kind == PeriodEventKind.Reopened ? reason : null;

        await unit.PeriodEvents.CreateAsync(new PeriodEvent(period.BookId, period.Id, kind, kept, exceptions, Now, Actor)
        {
            TenantId = tenant.TenantId
        }, ct).ConfigureAwait(false);
    }

    private async Task<CloseChecks> CloseChecksAsync(AccountingBook book, FiscalPeriod period, CancellationToken ct)
    {
        var checks = new CloseChecks();
        var end = period.EndDate;
        checks.Require("The period has ended", end >= Today ? $"Period {period.Number} of {period.Year} runs until {Day(end)}." : null,
            $"It ended on {Day(end)}.", canOverride: false);

        if (period.IsAdjustment)
        {
            await AddYearChecksAsync(checks, book, period, ct).ConfigureAwait(false);
        }
        else
        {
            var earlier = await unit.Periods.ListAsync(query => query.Where(item => item.BookId == book.Id && item.Status == PeriodStatus.Open
                    && item.Number != FiscalPeriod.AdjustmentNumber && item.StartDate < period.StartDate)
                .OrderBy(item => item.StartDate), ct).ConfigureAwait(false);

            checks.Require("Earlier periods are closed", earlier.Count == 0 ? null : $"Still open: {PeriodNames(earlier)}.",
                "No earlier period is open.");
        }

        var (pending, failed) = await OpenPostingsAsync(book, end, ct).ConfigureAwait(false);
        checks.Require("Stock, sales and settlements have posted", pending + failed == 0 ? null
                : $"Dated by {Day(end)} and not in the ledger: {pending} waiting, {failed} refused. See Stock Postings and Sales And Settlements.",
            "Nothing is waiting or refused.");

        var drafts = await DraftsAsync(book, end, period.IsAdjustment, ct).ConfigureAwait(false);
        checks.Require("No drafts are waiting", drafts.Count == 0 ? null
                : $"Post or discard drafts dated by {Day(end)}: {string.Join(", ", drafts.Select(item => $"{item.Count} {item.Name}"))}.",
            $"Every document dated by {Day(end)} is posted or discarded.");

        await AddReconciliationChecksAsync(checks, book, period, ct).ConfigureAwait(false);
        await AddAssetChecksAsync(checks, book, period, ct).ConfigureAwait(false);
        await AddBankChecksAsync(checks, book, end, ct).ConfigureAwait(false);
        return checks;
    }

    private async Task AddYearChecksAsync(CloseChecks checks, AccountingBook book, FiscalPeriod period, CancellationToken ct)
    {
        var months = await unit.Periods.ListAsync(query => query.Where(item => item.FiscalYearId == period.FiscalYearId
                && item.Status == PeriodStatus.Open && item.Number != FiscalPeriod.AdjustmentNumber)
            .OrderBy(item => item.Number), ct).ConfigureAwait(false);

        checks.Require("Periods 1 to 12 are closed", months.Count == 0 ? null : $"Close first: {PeriodNames(months)}.", "All twelve are closed.",
            canOverride: false);

        var earlier = await unit.FiscalYears.ListAsync(query => query
            .Where(item => item.BookId == book.Id && item.Year < period.Year && item.ClosedAt == null)
            .OrderBy(item => item.Year).Select(item => item.Year), ct).ConfigureAwait(false);

        checks.Require("Earlier years are closed", earlier.Count == 0 ? null : $"Close first: {string.Join(", ", earlier)}.",
            "No earlier year is open.", canOverride: false);

        checks.Require("Period 13 is open", period.IsOpen ? null
                : "Reopen period 13. The closing journal posts into it, and it is locked with the year.",
            "The closing journal can post into it.", canOverride: false);

        var retained = await RoleAccountAsync(book.Id, PostingRoles.RetainedEarnings, ct).ConfigureAwait(false);
        var account = retained is { } id ? (await AccountsAsync(book.Id, [id], ct).ConfigureAwait(false)).GetValueOrDefault(id) : null;

        checks.Require("Retained earnings is set up", account is { Type: AccountType.Equity, AcceptsPostings: true } ? null
                : "Map the posting role retained-earnings to an active equity account.",
            $"The profit moves to {account?.Code} {account?.Name}.", canOverride: false);

        if (await RoleAccountAsync(book.Id, PostingRoles.OpeningBalanceEquity, ct).ConfigureAwait(false) is { } openingId)
        {
            var opening = await AccountBalanceAsync(book.Id, openingId, period.EndDate, ct).ConfigureAwait(false);

            checks.Advise("Opening balance equity", opening == 0m ? null
                : $"It still holds {Amount(Math.Abs(opening))}. Accountants usually move it to capital or retained earnings once opening balances are agreed.");
        }
    }

    private async Task AddReconciliationChecksAsync(CloseChecks checks, AccountingBook book, FiscalPeriod period, CancellationToken ct)
    {
        var end = period.EndDate;
        var stock = await Handle(new GetStockValuationQuery(book.Id, null), ct).ConfigureAwait(false);

        checks.Require("Stock agrees with the ledger", !stock.IsSuccess ? stock.Message
                : stock.Data!.Difference == 0m ? null : $"The inventory accounts differ from the stock valuation by {Amount(stock.Data.Difference)}.",
            "The inventory accounts agree with the stock valuation as it stands now.");

        var payables = await Handle(new GetPayablesReconciliationQuery(book.Id, end), ct).ConfigureAwait(false);

        checks.Require("Payables agree with the ledger", !payables.IsSuccess ? payables.Message
            : Differences(payables.Data!.Rows.Select(row => (row.Account, row.Difference))), "Supplier balances agree.");

        var receivables = await Handle(new GetReceivablesReconciliationQuery(book.Id, end), ct).ConfigureAwait(false);

        checks.Require("Receivables and deposits agree with the ledger", !receivables.IsSuccess ? receivables.Message
            : Differences(receivables.Data!.Rows.Select(row => (row.Account, row.Difference))), "Customer balances and deposits agree.");

        var vat = await Handle(new GetVatSummaryQuery(book.Id, period.Id), ct).ConfigureAwait(false);

        checks.Require("VAT agrees with the ledger", !vat.IsSuccess ? vat.Message
                : Differences([("VAT output", vat.Data!.OutputDifference), ("VAT input", vat.Data.InputDifference)]),
            "The VAT accounts agree with the taxed lines.");

        if (!period.IsAdjustment && vat.Data is { } summary)
        {
            var settled = (summary.OutputBalance == 0m && summary.InputBalance == 0m)
                || summary.Settlement?.Status == nameof(VatDocumentStatus.Posted);

            checks.Advise("VAT is not settled", settled ? null
                : "This period has VAT and no posted settlement. It cannot be settled once the period is closed.");
        }
    }

    /// <summary>
    /// Every active bank and M-Pesa account needs a statement that reaches the period end and no statement line missing from the
    /// ledger. Ledger lines the bank has not shown yet, such as a late cheque, are normal and do not stop the close.
    /// </summary>
    private async Task AddBankChecksAsync(CloseChecks checks, AccountingBook book, DateOnly end, CancellationToken ct)
    {
        var accounts = await unit.CashAccounts.ListAsync(query => query
            .Where(item => item.BookId == book.Id && item.IsActive && item.Kind != CashAccountKind.Cash)
            .OrderBy(item => item.Name), ct).ConfigureAwait(false);

        var problems = new List<string>();

        foreach (var account in accounts)
        {
            var result = await Handle(new GetCashReconciliationQuery(account.Id, end), ct).ConfigureAwait(false);

            if (result.Data is not { } report)
            {
                problems.Add($"{account.Name}: {result.Message}");
                continue;
            }

            if (report.StatementDate is null && report.LedgerOnly.Count == 0)
            {
                // Registered but never used by the period end.
                continue;
            }

            if (report.StatementDate is null || report.StatementDate < end)
            {
                problems.Add($"{account.Name} has no statement up to {Day(end)}.");
            }
            else if (report.StatementOnly.Count > 0)
            {
                problems.Add($"{account.Name} has {report.StatementOnly.Count} statement line(s) to match or record.");
            }
            else if (report.Difference != 0m)
            {
                problems.Add($"{account.Name} differs from its statement by {Amount(report.Difference)}.");
            }
        }

        checks.Require("Bank and M-Pesa accounts are reconciled", problems.Count == 0 ? null : string.Join(" ", problems),
            accounts.Count == 0 ? "No bank or M-Pesa account is registered." : "Every account is reconciled to the period end.");
    }

    /// <summary>Stock, sales and settlement occurrences dated up to a day that the ledger does not hold.</summary>
    private async Task<(int Pending, int Failed)> OpenPostingsAsync(AccountingBook book, DateOnly to, CancellationToken ct)
    {
        var owner = book.LegalOwnerId;
        var stockPending = await unit.StockPostings.CountAsync(item => item.LegalOwnerId == owner && item.TransactionDate <= to
            && item.Status == StockPostingStatus.Pending, ct).ConfigureAwait(false);

        var sourcePending = await unit.SourcePostings.CountAsync(item => item.LegalOwnerId == owner && item.TransactionDate <= to
            && item.Status == SourcePostingStatus.Pending, ct).ConfigureAwait(false);

        var stockFailed = await unit.StockPostings.CountAsync(item => item.LegalOwnerId == owner && item.TransactionDate <= to
            && item.Status == StockPostingStatus.Failed, ct).ConfigureAwait(false);

        var sourceFailed = await unit.SourcePostings.CountAsync(item => item.LegalOwnerId == owner && item.TransactionDate <= to
            && item.Status == SourcePostingStatus.Failed, ct).ConfigureAwait(false);

        return (stockPending + sourcePending, stockFailed + sourceFailed);
    }

    /// <summary>Documents dated up to a day that still wait for a second person, by kind.</summary>
    private async Task<IReadOnlyList<(string Name, int Count)>> DraftsAsync(AccountingBook book, DateOnly to, bool withAdjustments,
        CancellationToken ct)
    {
        var id = book.Id;
        (string Name, int Count)[] counts =
        [
            ("journal(s)", await unit.Journals.CountAsync(item => item.BookId == id && item.Status == JournalStatus.Draft
                && item.TransactionDate <= to && (withAdjustments || !item.IsAdjustment), ct).ConfigureAwait(false)),
            ("supplier document(s)", await unit.SupplierDocuments.CountAsync(item => item.BookId == id && item.Status == PayablesStatus.Draft
                && item.DocumentDate <= to, ct).ConfigureAwait(false)),
            ("supplier payment(s)", await unit.SupplierPayments.CountAsync(item => item.BookId == id && item.Status == PayablesStatus.Draft
                && item.PaymentDate <= to, ct).ConfigureAwait(false)),
            ("customer receipt(s)", await unit.CustomerReceipts.CountAsync(item => item.BookId == id && item.Status == ReceivablesStatus.Draft
                && item.ReceiptDate <= to, ct).ConfigureAwait(false)),
            ("cash transaction(s)", await unit.CashTransactions.CountAsync(item => item.BookId == id && item.Status == CashTransactionStatus.Draft
                && item.TransactionDate <= to, ct).ConfigureAwait(false)),
            ("stock write-down(s)", await unit.WriteDowns.CountAsync(item => item.BookId == id && item.Status == WriteDownStatus.Draft
                && item.TransactionDate <= to, ct).ConfigureAwait(false)),
            ("VAT adjustment(s)", await unit.VatAdjustments.CountAsync(item => item.BookId == id && item.Status == VatDocumentStatus.Draft
                && item.TransactionDate <= to, ct).ConfigureAwait(false)),
            ("VAT settlement(s)", await unit.VatSettlements.CountAsync(item => item.BookId == id && item.Status == VatDocumentStatus.Draft
                && item.PeriodEnd <= to, ct).ConfigureAwait(false)),
            ("fixed asset(s)", await unit.FixedAssets.CountAsync(item => item.BookId == id && item.Status == AssetStatus.Draft
                && item.AcquisitionDate <= to, ct).ConfigureAwait(false)),
            ("asset disposal(s)", await unit.AssetDisposals.CountAsync(item => item.BookId == id && item.Status == AssetDisposalStatus.Draft
                && item.DisposalDate <= to, ct).ConfigureAwait(false))
        ];

        return counts.Where(item => item.Count > 0).ToArray();
    }

    private async Task<decimal> AccountBalanceAsync(Guid bookId, Guid accountId, DateOnly to, CancellationToken ct)
    {
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == bookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= to);

        return (await unit.JournalLines.ListAsync(query => query.Where(line => line.AccountId == accountId)
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .GroupBy(_ => 1).Select(group => group.Sum(line => line.Debit - line.Credit)), ct).ConfigureAwait(false)).FirstOrDefault();
    }

    private static string? Differences(IEnumerable<(string Account, decimal Difference)> rows)
    {
        var wrong = rows.Where(row => row.Difference != 0m).Select(row => $"{row.Account} differs by {Amount(row.Difference)}.").ToArray();
        return wrong.Length == 0 ? null : string.Join(" ", wrong);
    }

    private static string PeriodNames(IEnumerable<FiscalPeriod> periods)
    {
        return string.Join(", ", periods.Select(item => string.Create(CultureInfo.InvariantCulture, $"{item.Year}-{item.Number:00}")));
    }

    private static string Day(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static string Amount(decimal value)
    {
        return value.ToString("N2", CultureInfo.InvariantCulture);
    }

    private sealed record ProfitBalance(Guid AccountId, Guid? BranchId, decimal Balance);
}
