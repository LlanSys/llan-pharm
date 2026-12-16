using LP.Application.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Cash.Enums;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    private const int MatchingLimit = 1_000;
    private const int RecentMatchLimit = 50;

    public async Task<AppResponse<IReadOnlyList<BankStatementResponse>>> Handle(GetBankStatementsQuery request, CancellationToken ct)
    {
        if (!await unit.CashAccounts.AnyAsync(item => item.Id == request.CashAccountId, ct).ConfigureAwait(false))
        {
            return AppResponses.Failure<IReadOnlyList<BankStatementResponse>>("Cash account not found.");
        }

        var rows = await unit.BankStatements.ListAsync(query => query.Where(item => item.CashAccountId == request.CashAccountId)
            .OrderByDescending(item => item.ToDate).ThenByDescending(item => item.CreatedAt).Take(CashListLimit)
            .Select(item => new BankStatementResponse(item.Id, item.FileName, item.FromDate, item.ToDate, item.OpeningBalance, item.ClosingBalance,
                item.Lines.Count(line => !line.IsBroughtForward), item.DuplicateCount, item.SkippedCount, item.IsVoided, item.CreatedBy, "",
                item.CreatedAt)), ct).ConfigureAwait(false);

        var names = await NamesAsync(rows.Select(row => row.CreatedBy), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<BankStatementResponse>>(rows.Select(row => row with { CreatedByName = names[row.CreatedBy] }).ToArray());
    }

    /// <summary>
    /// Imports a statement whole or not at all. Its rows must add up from the opening to the closing balance, it must follow on
    /// from what is already imported, and afterwards the stored lines must still add up to its closing balance. Rows already
    /// imported from an overlapping export are counted, not added.
    /// </summary>
    public async Task<AppResponse<Guid>> Handle(ImportBankStatementCommand request, CancellationToken ct)
    {
        var located = await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == request.CashAccountId, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Cash account not found.");
        }

        if (!located.IsActive || located.Layout is null)
        {
            return Fail(located.Kind == CashAccountKind.Cash
                ? "A cash account has no statement to import."
                : $"Set a statement layout on {located.Name} and keep it active before importing.");
        }

        using var reader = new StreamReader(request.Content, leaveOpen: true);
        var file = StatementFile.Parse(await reader.ReadToEndAsync(ct).ConfigureAwait(false), located.Layout);

        if (file.Error is not null)
        {
            return Fail(file.Error);
        }

        if (file.Rows.FirstOrDefault(row => row.Date < request.FromDate || row.Date > request.ToDate) is { } outside)
        {
            return Fail(FormattableString.Invariant($"The file has a row dated {outside.Date:yyyy-MM-dd}, outside the statement period."));
        }

        var movement = file.Rows.Sum(row => row.Amount);

        if (request.OpeningBalance + movement != request.ClosingBalance)
        {
            return Fail(FormattableString.Invariant(
                $"The opening balance {request.OpeningBalance:0.00} and the file's rows {movement:0.00} give {request.OpeningBalance + movement:0.00}, not the closing balance {request.ClosingBalance:0.00}. Check the balances, the period and the layout."));
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var earlier = await unit.BankStatements.ListAsync(query => query.Where(item => item.CashAccountId == located.Id && !item.IsVoided)
                .Select(item => new { item.FromDate, item.ToDate }), ct).ConfigureAwait(false);

            if (earlier.Count > 0)
            {
                var first = earlier.Min(item => item.FromDate);
                var last = earlier.Max(item => item.ToDate);

                if (request.FromDate < first || request.FromDate > last.AddDays(1))
                {
                    return Fail(FormattableString.Invariant(
                        $"Statements are imported from {first:yyyy-MM-dd} to {last:yyyy-MM-dd}. The next one must start in that period or on the day after it."));
                }

                var expected = await StatementBalanceAsync(located.Id, request.FromDate.AddDays(-1), ct).ConfigureAwait(false);

                if (expected != request.OpeningBalance)
                {
                    return Fail(FormattableString.Invariant(
                        $"The statements already imported end {request.FromDate.AddDays(-1):yyyy-MM-dd} at {expected:0.00}, not at this opening balance of {request.OpeningBalance:0.00}."));
                }
            }

            var keys = StatementFile.Fingerprints(file.Rows);
            var known = (await unit.BankStatementLines.ListAsync(query => query.Where(item => item.CashAccountId == located.Id && !item.IsVoided
                && item.Date >= request.FromDate && item.Date <= request.ToDate).Select(item => item.Fingerprint), ct).ConfigureAwait(false))
                .ToHashSet(StringComparer.Ordinal);

            var duplicates = keys.Count(known.Contains);

            if (earlier.Count > 0 && duplicates == keys.Count && request.ToDate <= earlier.Max(item => item.ToDate))
            {
                return Fail("Every row of this statement is already imported.");
            }

            if (duplicates < known.Count)
            {
                return Fail("Lines already imported for this period are missing from this file or differ from it. Export the whole period again, or void the earlier import.");
            }

            var statement = new BankStatement(located.BookId, located.Id, Clip(request.FileName, 200), request.FromDate, request.ToDate, request.OpeningBalance,
                request.ClosingBalance, duplicates, file.Skipped, Actor)
            {
                TenantId = tenant.TenantId
            };

            if (earlier.Count == 0)
            {
                statement.BringForward();
            }

            for (var index = 0; index < file.Rows.Count; index++)
            {
                if (!known.Contains(keys[index]))
                {
                    statement.AddLine(file.Rows[index], keys[index]);
                }
            }

            await unit.BankStatements.CreateAsync(statement, ct).ConfigureAwait(false);
            return await SaveAsync(statement.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(VoidBankStatementCommand request, CancellationToken ct)
    {
        var located = await unit.BankStatements.FirstOrDefaultAsync(query => query.Where(item => item.Id == request.Id)
            .Select(item => new { item.BookId, item.CashAccountId }), ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Statement not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var latest = await unit.BankStatements.FirstOrDefaultAsync(query => query
                .Where(item => item.CashAccountId == located.CashAccountId && !item.IsVoided)
                .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).Select(item => item.Id), ct).ConfigureAwait(false);

            if (latest != request.Id)
            {
                return Fail("Only the latest import that is not voided can be voided.");
            }

            var lineIds = unit.BankStatementLines.FindAll().Where(item => item.StatementId == request.Id).Select(item => item.Id);

            if (await unit.BankMatchItems.AnyAsync(item => !item.IsReleased && item.StatementLineId != null && lineIds.Contains(item.StatementLineId.Value), ct)
                    .ConfigureAwait(false)
                || await unit.CashTransactions.AnyAsync(item => item.Status == CashTransactionStatus.Draft && item.StatementLineId != null
                    && lineIds.Contains(item.StatementLineId.Value), ct).ConfigureAwait(false))
            {
                return Fail("Undo the matches and discard the drafts that use this statement's lines first.");
            }

            var statement = (await unit.BankStatements.FindByIdAsync(request.Id, ct).ConfigureAwait(false))!;
            statement.Void(Actor, Now);
            return await SaveAsync(statement.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<CashMatchingResponse>> Handle(GetCashMatchingQuery request, CancellationToken ct)
    {
        var cash = await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == request.CashAccountId, ct).ConfigureAwait(false);

        if (cash is null)
        {
            return AppResponses.Failure<CashMatchingResponse>("Cash account not found.");
        }

        var matchedStatement = MatchedStatementLines();
        var matchedLedger = MatchedLedgerLines();
        var statement = await unit.BankStatementLines.ListAsync(query => query
            .Where(item => item.CashAccountId == cash.Id && !item.IsVoided && !matchedStatement.Contains(item.Id))
            .OrderBy(item => item.Date).ThenBy(item => item.Id).Take(MatchingLimit + 1), ct).ConfigureAwait(false);

        var ledger = await LedgerLinesAsync(cash, query => query.Where(line => !matchedLedger.Contains(line.Id)), MatchingLimit + 1, ct).ConfigureAwait(false);
        var hasMore = statement.Count > MatchingLimit || ledger.Count > MatchingLimit;
        var statementPage = statement.Take(MatchingLimit).ToArray();
        var ledgerPage = ledger.Take(MatchingLimit).ToArray();
        var drafts = await DraftsByLineAsync(cash.BookId, ct).ConfigureAwait(false);

        // A line that a draft already explains is matched when the draft is posted, so it is not suggested meanwhile.
        var suggestions = StatementMatching.Suggest(
            statementPage.Where(item => !drafts.ContainsKey(item.Id))
                .Select(item => new MatchCandidate(item.Id, item.Date, item.Amount, $"{item.Reference} {item.Description}", item.IsBroughtForward)).ToArray(),
            ledgerPage.Select(item => new MatchCandidate(item.Id, item.Date, item.Amount, item.Narration)).ToArray());

        var recent = await unit.BankMatches.ListAsync(query => query.Where(item => item.CashAccountId == cash.Id && item.UndoneAt == null)
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).Take(RecentMatchLimit), ct).ConfigureAwait(false);

        var statementIds = recent.SelectMany(item => item.Items).Select(item => item.StatementLineId).OfType<Guid>().ToArray();
        var ledgerIds = recent.SelectMany(item => item.Items).Select(item => item.JournalLineId).OfType<Guid>().ToArray();
        var statementLines = (await unit.BankStatementLines.ListAsync(query => query.Where(item => statementIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => Line(item, drafts));

        var ledgerLines = (await LedgerLinesAsync(cash, query => query.Where(line => ledgerIds.Contains(line.Id)), int.MaxValue, ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var names = await NamesAsync(recent.Select(item => item.CreatedBy), ct).ConfigureAwait(false);

        return AppResponses.Success(new CashMatchingResponse(cash.Id, statementPage.Select(item => Line(item, drafts)).ToArray(), ledgerPage,
            suggestions.Select(item => new MatchSuggestionResponse(item.StatementLineId, item.LedgerLineId, item.ByReference)).ToArray(),
            recent.Select(item => new BankMatchResponse(item.Id,
                item.Items.Where(line => line.StatementLineId.HasValue).Select(line => statementLines[line.StatementLineId!.Value]).ToArray(),
                item.Items.Where(line => line.JournalLineId.HasValue).Select(line => ledgerLines[line.JournalLineId!.Value]).ToArray(),
                item.CreatedBy, names[item.CreatedBy], item.CreatedAt)).ToArray(), hasMore));
    }

    public async Task<AppResponse<Guid>> Handle(CreateBankMatchesCommand request, CancellationToken ct)
    {
        var cash = await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == request.CashAccountId, ct).ConfigureAwait(false);

        if (cash is null)
        {
            return Fail("Cash account not found.");
        }

        return await WriteAsync(cash.BookId, async () =>
        {
            var groups = request.Request.Matches;
            var statementIds = groups.SelectMany(item => item.StatementLineIds).ToArray();
            var ledgerIds = groups.SelectMany(item => item.LedgerLineIds).ToArray();
            var matchedStatement = MatchedStatementLines();
            var matchedLedger = MatchedLedgerLines();
            var statement = (await unit.BankStatementLines.ListAsync(query => query.Where(item => item.CashAccountId == cash.Id && !item.IsVoided
                && statementIds.Contains(item.Id) && !matchedStatement.Contains(item.Id)), ct).ConfigureAwait(false)).ToDictionary(item => item.Id);

            var ledger = (await LedgerLinesAsync(cash, query => query.Where(line => ledgerIds.Contains(line.Id) && !matchedLedger.Contains(line.Id)),
                int.MaxValue, ct).ConfigureAwait(false)).ToDictionary(item => item.Id);

            if (statement.Count != statementIds.Length || ledger.Count != ledgerIds.Length)
            {
                return Fail("Some of these lines are already matched or belong to another account. Refresh and try again.");
            }

            if (await unit.CashTransactions.AnyAsync(item => item.Status == CashTransactionStatus.Draft && item.StatementLineId != null
                && statementIds.Contains(item.StatementLineId.Value), ct).ConfigureAwait(false))
            {
                return Fail("A draft already explains one of these statement lines. Post or discard it first.");
            }

            foreach (var group in groups)
            {
                var match = new BankMatch(cash.BookId, cash.Id, Actor) { TenantId = tenant.TenantId };

                foreach (var id in group.StatementLineIds)
                {
                    match.AddStatementLine(id, statement[id].Date, statement[id].Amount);
                }

                foreach (var id in group.LedgerLineIds)
                {
                    match.AddLedgerLine(id, ledger[id].Date, ledger[id].Amount);
                }

                if (match.BalanceError() is { } error)
                {
                    return Fail(error);
                }

                await unit.BankMatches.CreateAsync(match, ct).ConfigureAwait(false);
            }

            return await SaveAsync(cash.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(UndoBankMatchCommand request, CancellationToken ct)
    {
        var located = await unit.BankMatches.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Match not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var match = (await unit.BankMatches.FindByIdAsync(request.Id, ct).ConfigureAwait(false))!;
            return match.Undo(Actor, Now) ? await SaveAsync(match.Id, ct).ConfigureAwait(false) : Fail("This match is already undone.");
        }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// The bank reconciliation on a date. A line counts as agreed only when its whole match is dated by then, so a cheque matched
    /// to a later statement is still outstanding in an earlier report.
    /// </summary>
    public async Task<AppResponse<CashReconciliationResponse>> Handle(GetCashReconciliationQuery request, CancellationToken ct)
    {
        var cash = await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == request.CashAccountId, ct).ConfigureAwait(false);

        if (cash is null)
        {
            return AppResponses.Failure<CashReconciliationResponse>("Cash account not found.");
        }

        if (cash.Kind == CashAccountKind.Cash)
        {
            return AppResponses.Failure<CashReconciliationResponse>("Notes and coins have no statement. Choose a bank or M-Pesa account.");
        }

        var asAt = request.AsAt;
        var later = unit.BankMatchItems.FindAll().Where(item => !item.IsReleased && item.Date > asAt).Select(item => item.MatchId);
        var agreed = unit.BankMatchItems.FindAll().Where(item => !item.IsReleased && !later.Contains(item.MatchId));
        var agreedStatement = agreed.Where(item => item.StatementLineId != null).Select(item => item.StatementLineId!.Value);
        var agreedLedger = agreed.Where(item => item.JournalLineId != null).Select(item => item.JournalLineId!.Value);
        var statementOnly = await unit.BankStatementLines.ListAsync(query => query.Where(item => item.CashAccountId == cash.Id && !item.IsVoided
            && item.Date <= asAt && !agreedStatement.Contains(item.Id)).OrderBy(item => item.Date).ThenBy(item => item.Id), ct).ConfigureAwait(false);

        var ledgerOnly = await LedgerLinesAsync(cash, query => query.Where(line => !agreedLedger.Contains(line.Id)), int.MaxValue, ct, asAt)
            .ConfigureAwait(false);

        var drafts = await DraftsByLineAsync(cash.BookId, ct).ConfigureAwait(false);
        var reached = await unit.BankStatements.FirstOrDefaultAsync(query => query.Where(item => item.CashAccountId == cash.Id && !item.IsVoided)
            .OrderByDescending(item => item.ToDate).Select(item => (DateOnly?)item.ToDate), ct).ConfigureAwait(false);

        var accounts = await AccountsAsync(cash.BookId, [cash.AccountId], ct).ConfigureAwait(false);
        var statementBalance = await StatementBalanceAsync(cash.Id, asAt, ct).ConfigureAwait(false);
        var ledgerBalance = await LedgerBalanceAsync(cash, asAt, ct).ConfigureAwait(false);
        var ledgerOnlyTotal = ledgerOnly.Sum(item => item.Amount);
        var statementOnlyTotal = statementOnly.Sum(item => item.Amount);
        var expected = statementBalance + ledgerOnlyTotal - statementOnlyTotal;
        return AppResponses.Success(new CashReconciliationResponse(cash.Id, cash.Name, Label(accounts, cash.AccountId), asAt, reached, statementBalance,
            ledgerOnly, ledgerOnlyTotal, statementOnly.Select(item => Line(item, drafts)).ToArray(), statementOnlyTotal, expected, ledgerBalance,
            expected - ledgerBalance));
    }

    private IQueryable<Guid> MatchedStatementLines()
    {
        return unit.BankMatchItems.FindAll().Where(item => !item.IsReleased && item.StatementLineId != null).Select(item => item.StatementLineId!.Value);
    }

    private IQueryable<Guid> MatchedLedgerLines()
    {
        return unit.BankMatchItems.FindAll().Where(item => !item.IsReleased && item.JournalLineId != null).Select(item => item.JournalLineId!.Value);
    }

    /// <summary>Posted ledger lines of a cash account by posting date, so they add up to the ledger balance of the same date.</summary>
    private Task<List<CashLedgerLineResponse>> LedgerLinesAsync(CashAccount cash, Func<IQueryable<JournalLine>, IQueryable<JournalLine>> filter, int limit,
        CancellationToken ct, DateOnly? asAt = null)
    {
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == cash.BookId && journal.Status == JournalStatus.Posted
            && (asAt == null || journal.PostingDate <= asAt));

        return unit.JournalLines.ListAsync(query => filter(query.Where(line => line.AccountId == cash.AccountId
                && (cash.BranchId == null || line.BranchId == cash.BranchId)))
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .OrderBy(item => item.journal.PostingDate).ThenBy(item => item.journal.Number).ThenBy(item => item.line.LineNumber).Take(limit)
            .Select(item => new CashLedgerLineResponse(item.line.Id, item.journal.Id, item.journal.Number, item.journal.PostingDate!.Value,
                item.line.Narration == null ? item.journal.Narration : item.journal.Narration + " - " + item.line.Narration, item.journal.SourceKind,
                item.line.Debit - item.line.Credit)), ct);
    }

    private async Task<decimal> LedgerBalanceAsync(CashAccount cash, DateOnly? asAt, CancellationToken ct)
    {
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == cash.BookId && journal.Status == JournalStatus.Posted
            && (asAt == null || journal.PostingDate <= asAt)).Select(journal => journal.Id);

        return (await unit.JournalLines.ListAsync(query => query
            .Where(line => line.AccountId == cash.AccountId && (cash.BranchId == null || line.BranchId == cash.BranchId) && journals.Contains(line.JournalId))
            .GroupBy(_ => 1).Select(group => group.Sum(line => line.Debit - line.Credit)), ct).ConfigureAwait(false)).FirstOrDefault();
    }

    /// <summary>What the bank held at the end of a day: every imported line up to it, the balance brought forward included.</summary>
    private async Task<decimal> StatementBalanceAsync(Guid cashAccountId, DateOnly asAt, CancellationToken ct)
    {
        return (await unit.BankStatementLines.ListAsync(query => query
            .Where(item => item.CashAccountId == cashAccountId && !item.IsVoided && item.Date <= asAt)
            .GroupBy(_ => 1).Select(group => group.Sum(item => item.Amount)), ct).ConfigureAwait(false)).FirstOrDefault();
    }

    private async Task<Dictionary<Guid, Guid>> DraftsByLineAsync(Guid bookId, CancellationToken ct)
    {
        return (await unit.CashTransactions.ListAsync(query => query.Where(item => item.BookId == bookId && item.StatementLineId != null
            && item.Status == CashTransactionStatus.Draft), ct).ConfigureAwait(false)).ToDictionary(item => item.StatementLineId!.Value, item => item.Id);
    }

    private static StatementLineResponse Line(BankStatementLine line, Dictionary<Guid, Guid> drafts)
    {
        return new StatementLineResponse(line.Id, line.Date, line.Description, line.Reference, line.Amount, line.IsBroughtForward,
            drafts.TryGetValue(line.Id, out var draft) ? draft : null);
    }
}
