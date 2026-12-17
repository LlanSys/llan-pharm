using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<TrialBalanceResponse>> Handle(GetTrialBalanceQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<TrialBalanceResponse>("Choose an existing set of books.");
        }

        var from = request.From;
        var to = request.To;
        var branchId = request.BranchId;
        var journals = unit.Journals.FindAll();
        var beforeClose = request.BeforeYearEndClose;
        var yearStart = new DateOnly(to.Year, 1, 1);

        // Only the closing journal of the report's own year is left out: earlier years must stay in retained earnings.
        var totals = await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .Where(item => item.journal.BookId == request.BookId && item.journal.Status == JournalStatus.Posted
                && item.journal.PostingDate <= to && (branchId == null || item.line.BranchId == branchId)
                && (!beforeClose || item.journal.SourceKind != JournalSources.YearEndClose || item.journal.TransactionDate < yearStart))
            .GroupBy(item => item.line.AccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                OpeningDebit = group.Sum(item => item.journal.PostingDate < from ? item.line.Debit : 0m),
                OpeningCredit = group.Sum(item => item.journal.PostingDate < from ? item.line.Credit : 0m),
                MovementDebit = group.Sum(item => item.journal.PostingDate >= from ? item.line.Debit : 0m),
                MovementCredit = group.Sum(item => item.journal.PostingDate >= from ? item.line.Credit : 0m)
            }), ct).ConfigureAwait(false);
        var accounts = await AccountsAsync(request.BookId, totals.Select(total => total.AccountId), ct).ConfigureAwait(false);
        var rows = totals
            .Select(total =>
            {
                var account = accounts[total.AccountId];
                var opening = total.OpeningDebit - total.OpeningCredit;
                var closing = opening + total.MovementDebit - total.MovementCredit;
                return new TrialBalanceRow(account.Id, account.Code, account.Name, account.Type.ToString(), Math.Max(opening, 0),
                    Math.Max(-opening, 0), total.MovementDebit, total.MovementCredit, Math.Max(closing, 0), Math.Max(-closing, 0));
            })
            .Where(row => row.OpeningDebit != 0 || row.OpeningCredit != 0 || row.MovementDebit != 0 || row.MovementCredit != 0)
            .OrderBy(row => row.Code, StringComparer.Ordinal)
            .ToArray();

        var cutoff = await CutoffAsync(book, from, to, ct).ConfigureAwait(false);
        return AppResponses.Success(new TrialBalanceResponse(request.BookId, from, to, branchId, rows, rows.Sum(row => row.ClosingDebit),
            rows.Sum(row => row.ClosingCredit), beforeClose, cutoff));
    }

    public async Task<AppResponse<AccountLedgerResponse>> Handle(GetAccountLedgerQuery request, CancellationToken ct)
    {
        var account = await unit.Accounts.FirstOrDefaultAsync(item => item.Id == request.AccountId, ct).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.Failure<AccountLedgerResponse>("The account was not found.");
        }

        var from = request.From;
        var to = request.To;
        var branchId = request.BranchId;
        var journals = unit.Journals.FindAll();
        var opening = await unit.JournalLines.FirstOrDefaultAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .Where(item => item.line.AccountId == account.Id && item.journal.Status == JournalStatus.Posted
                && item.journal.PostingDate < from && (branchId == null || item.line.BranchId == branchId))
            .GroupBy(item => 1)
            .Select(group => (decimal?)group.Sum(item => item.line.Debit - item.line.Credit)), ct).ConfigureAwait(false) ?? 0m;
        var closing = await unit.JournalLines.FirstOrDefaultAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .Where(item => item.line.AccountId == account.Id && item.journal.Status == JournalStatus.Posted
                && item.journal.PostingDate <= to && (branchId == null || item.line.BranchId == branchId))
            .GroupBy(item => 1)
            .Select(group => (decimal?)group.Sum(item => item.line.Debit - item.line.Credit)), ct).ConfigureAwait(false) ?? 0m;
        var lines = await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .Where(item => item.line.AccountId == account.Id && item.journal.Status == JournalStatus.Posted
                && item.journal.PostingDate >= from && item.journal.PostingDate <= to && (branchId == null || item.line.BranchId == branchId))
            .OrderBy(item => item.journal.PostingDate).ThenBy(item => item.journal.Number).ThenBy(item => item.line.LineNumber)
            .Take(LedgerRowLimit + 1)
            .Select(item => new
            {
                item.journal.Id,
                Number = item.journal.Number!.Value,
                PostingDate = item.journal.PostingDate!.Value,
                item.journal.TransactionDate,
                Narration = item.line.Narration ?? item.journal.Narration,
                item.line.BranchId,
                item.line.Debit,
                item.line.Credit
            }), ct).ConfigureAwait(false);
        var balance = opening;
        var rows = new List<AccountLedgerRow>(Math.Min(lines.Count, LedgerRowLimit));

        foreach (var line in lines.Take(LedgerRowLimit))
        {
            balance += line.Debit - line.Credit;
            rows.Add(new AccountLedgerRow(line.Id, line.Number, line.PostingDate, line.TransactionDate, line.Narration, line.BranchId,
                line.Debit, line.Credit, balance));
        }

        return AppResponses.Success(new AccountLedgerResponse(account.Id, account.Code, account.Name, account.Type.ToString(), from, to, opening,
            rows, closing, lines.Count > LedgerRowLimit));
    }
}
