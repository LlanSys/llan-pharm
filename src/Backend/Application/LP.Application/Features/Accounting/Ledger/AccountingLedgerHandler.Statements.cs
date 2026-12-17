using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>Profit and loss and balance sheet, straight from posted journal lines (M13.7, AT-FIN-08).</summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<GetProfitAndLossQuery, AppResponse<ProfitAndLossResponse>>,
    IRequestHandler<GetBalanceSheetQuery, AppResponse<BalanceSheetResponse>>
{
    public async Task<AppResponse<ProfitAndLossResponse>> Handle(GetProfitAndLossQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<ProfitAndLossResponse>("Choose an existing set of books.");
        }

        var (year, number) = (request.Year, request.PeriodNumber);
        var periods = await unit.Periods.ListAsync(query => query
            .Where(period => period.BookId == book.Id && (period.Year == year || period.Year == year - 1)), ct).ConfigureAwait(false);

        if (periods.FirstOrDefault(period => period.Year == year && period.Number == number) is not { } chosen)
        {
            return AppResponses.Failure<ProfitAndLossResponse>("Choose a period of this set of books.");
        }

        var accounts = (await unit.Accounts.ListAsync(query => query.Where(account => account.BookId == book.Id), ct).ConfigureAwait(false))
            .ToDictionary(account => account.Id);

        var profitIds = accounts.Values.Where(account => AccountTypeRules.IsProfitAndLoss(account.Type)).Select(account => account.Id).ToArray();
        var periodIds = periods.Select(period => period.Id).ToArray();
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == book.Id && journal.Status == JournalStatus.Posted
            && journal.SourceKind != JournalSources.YearEndClose && journal.PeriodId != null && periodIds.Contains(journal.PeriodId.Value));

        var sums = await unit.JournalLines.ListAsync(query => query
            .Where(line => profitIds.Contains(line.AccountId))
            .Join(journals, line => line.JournalId, journal => journal.Id,
                (line, journal) => new { line.AccountId, line.BranchId, PeriodId = journal.PeriodId!.Value, Balance = line.Debit - line.Credit })
            .GroupBy(item => new { item.AccountId, item.BranchId, item.PeriodId })
            .Select(group => new { group.Key.AccountId, group.Key.BranchId, group.Key.PeriodId, Balance = group.Sum(item => item.Balance) }), ct)
            .ConfigureAwait(false);

        var periodById = periods.ToDictionary(period => period.Id);
        var (previousYear, previousNumber) = number == 1 ? (year - 1, 12) : (year, number - 1);

        // Debit positive here; a section turns the sign so that its normal figure is positive.
        ProfitFigures Figures(Guid periodId, decimal balance)
        {
            var period = periodById[periodId];
            return new ProfitFigures(
                period.Year == year && period.Number == number ? balance : 0m,
                period.Year == previousYear && period.Number == previousNumber ? balance : 0m,
                period.Year == year && period.Number <= number ? balance : 0m,
                period.Year == year - 1 && period.Number <= number ? balance : 0m);
        }

        var costRoot = await RoleAccountAsync(book.Id, PostingRoles.CostOfSales, ct).ConfigureAwait(false) is { } cost
            ? Root(accounts, cost)
            : (Guid?)null;

        string SectionOf(LedgerAccount account)
        {
            if (account.Type == AccountType.Income)
            {
                return ProfitAndLossSections.Income;
            }

            return Root(accounts, account.Id) == costRoot ? ProfitAndLossSections.CostOfSales : ProfitAndLossSections.OperatingExpenses;
        }

        var rows = sums.Where(item => request.BranchId is null || item.BranchId == request.BranchId)
            .GroupBy(item => item.AccountId)
            .Select(group =>
            {
                var account = accounts[group.Key];
                var total = group.Aggregate(ProfitFigures.Zero, (sum, item) => sum + Figures(item.PeriodId, item.Balance));
                return new ProfitAndLossRow(SectionOf(account), account.Id, account.Code, account.Name,
                    account.Type == AccountType.Income ? ProfitFigures.Zero - total : total);
            })
            .Where(row => !row.Figures.IsZero)
            .OrderBy(row => row.Code, StringComparer.Ordinal).ToArray();

        ProfitFigures Total(string section)
        {
            return rows.Where(row => row.Section == section).Aggregate(ProfitFigures.Zero, (sum, row) => sum + row.Figures);
        }

        var income = Total(ProfitAndLossSections.Income);
        var costs = Total(ProfitAndLossSections.CostOfSales);
        var expenses = Total(ProfitAndLossSections.OperatingExpenses);
        var gross = income - costs;
        var outside = request.BranchId is null
            ? null
            : sums.Where(item => item.BranchId is null).Aggregate(ProfitFigures.Zero, (sum, item) => sum - Figures(item.PeriodId, item.Balance));

        var cutoff = await CutoffAsync(book, new DateOnly(year, 1, 1), chosen.EndDate, ct).ConfigureAwait(false);
        return AppResponses.Success(new ProfitAndLossResponse(book.Id, year, number, chosen.StartDate, chosen.EndDate, request.BranchId, rows,
            income, costs, gross, expenses, gross - expenses, outside, cutoff));
    }

    public async Task<AppResponse<BalanceSheetResponse>> Handle(GetBalanceSheetQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<BalanceSheetResponse>("Choose an existing set of books.");
        }

        var asAt = request.AsAt;
        var comparativeDate = new DateOnly(asAt.Year - 1, 12, 31);
        var accounts = (await unit.Accounts.ListAsync(query => query.Where(account => account.BookId == book.Id), ct).ConfigureAwait(false))
            .ToDictionary(account => account.Id);

        var now = await PositionAsync(book.Id, asAt, request.BranchId, accounts, ct).ConfigureAwait(false);
        var before = await PositionAsync(book.Id, comparativeDate, request.BranchId, accounts, ct).ConfigureAwait(false);
        var rows = now.Balances.Keys.Union(before.Balances.Keys)
            .Select(id => new BalanceSheetRow(Section(accounts[id].Type), id, accounts[id].Code, accounts[id].Name,
                now.Balances.GetValueOrDefault(id), before.Balances.GetValueOrDefault(id)))
            .Where(row => row.Amount != 0m || row.Comparative != 0m)
            .OrderBy(row => row.Code, StringComparer.Ordinal).ToList();

        if (now.EarlierEarnings != 0m || before.EarlierEarnings != 0m)
        {
            rows.Add(new BalanceSheetRow(BalanceSheetSections.Equity, null, "", "Earnings of earlier years not yet closed", now.EarlierEarnings,
                before.EarlierEarnings));
        }

        if (now.YearEarnings != 0m || before.YearEarnings != 0m)
        {
            rows.Add(new BalanceSheetRow(BalanceSheetSections.Equity, null, "", "Earnings of the year to date", now.YearEarnings, before.YearEarnings));
        }

        BalanceSheetTotals Totals(Func<BalanceSheetRow, decimal> amount)
        {
            return new BalanceSheetTotals(rows.Where(row => row.Section == BalanceSheetSections.Assets).Sum(amount),
                rows.Where(row => row.Section == BalanceSheetSections.Liabilities).Sum(amount),
                rows.Where(row => row.Section == BalanceSheetSections.Equity).Sum(amount));
        }

        var cutoff = await CutoffAsync(book, new DateOnly(asAt.Year, 1, 1), asAt, ct).ConfigureAwait(false);
        return AppResponses.Success(new BalanceSheetResponse(book.Id, asAt, comparativeDate, request.BranchId, rows, Totals(row => row.Amount),
            Totals(row => row.Comparative), cutoff));
    }

    /// <summary>
    /// Balance-sheet accounts with their normal side positive, and the profit not yet closed to retained earnings, split at
    /// 1 January of the report's year.
    /// </summary>
    private async Task<Position> PositionAsync(Guid bookId, DateOnly asAt, Guid? branchId, Dictionary<Guid, LedgerAccount> accounts,
        CancellationToken ct)
    {
        var yearStart = new DateOnly(asAt.Year, 1, 1);
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == bookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= asAt);

        var sums = await unit.JournalLines.ListAsync(query => query
            .Where(line => branchId == null || line.BranchId == branchId)
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .GroupBy(item => item.line.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Balance = group.Sum(item => item.line.Debit - item.line.Credit),
                Earlier = group.Sum(item => item.journal.PostingDate < yearStart ? item.line.Debit - item.line.Credit : 0m)
            }), ct).ConfigureAwait(false);

        var balances = new Dictionary<Guid, decimal>();
        decimal earlier = 0m, year = 0m;

        foreach (var item in sums)
        {
            var type = accounts[item.AccountId].Type;

            if (AccountTypeRules.IsProfitAndLoss(type))
            {
                earlier -= item.Earlier;
                year -= item.Balance - item.Earlier;
            }
            else
            {
                balances[item.AccountId] = AccountTypeRules.IsDebitNormal(type) ? item.Balance : -item.Balance;
            }
        }

        return new Position(balances, earlier, year);
    }

    /// <summary>What a report up to a date may still be missing, and which periods in its range can still change.</summary>
    private async Task<ReportCutoffResponse> CutoffAsync(AccountingBook book, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var (pending, failed) = await OpenPostingsAsync(book, to, ct).ConfigureAwait(false);
        var drafts = (await DraftsAsync(book, to, true, ct).ConfigureAwait(false)).Sum(item => item.Count);
        var late = await unit.Journals.CountAsync(journal => journal.BookId == book.Id && journal.Status == JournalStatus.Posted && journal.IsLate
            && journal.PostingDate >= from && journal.PostingDate <= to, ct).ConfigureAwait(false);

        var open = await unit.Periods.ListAsync(query => query.Where(period => period.BookId == book.Id && period.Status == PeriodStatus.Open
            && period.StartDate <= to && period.EndDate >= from).OrderBy(period => period.Year).ThenBy(period => period.Number), ct).ConfigureAwait(false);

        return new ReportCutoffResponse(Now, book.LastJournalNumber, pending, failed, drafts, late,
            open.Select(period => PeriodNames([period])).ToArray());
    }

    /// <summary>The top header an account sits under, or the account itself.</summary>
    private static Guid Root(Dictionary<Guid, LedgerAccount> accounts, Guid id)
    {
        while (accounts.TryGetValue(id, out var account) && account.ParentId is { } parent)
        {
            id = parent;
        }

        return id;
    }

    private static string Section(AccountType type)
    {
        return type switch
        {
            AccountType.Asset => BalanceSheetSections.Assets,
            AccountType.Liability => BalanceSheetSections.Liabilities,
            _ => BalanceSheetSections.Equity
        };
    }

    private sealed record Position(Dictionary<Guid, decimal> Balances, decimal EarlierEarnings, decimal YearEarnings);
}
