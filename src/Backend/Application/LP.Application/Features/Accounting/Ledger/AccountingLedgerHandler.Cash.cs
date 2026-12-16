using LP.Application.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Cash.Enums;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// Cash and bank (M13.5): registered bank, M-Pesa and branch cash accounts, and the receipts, payments and transfers no other
/// subledger records. One person prepares a transaction and another posts it.
/// </summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<GetCashAccountsQuery, AppResponse<IReadOnlyList<CashAccountResponse>>>,
    IRequestHandler<CreateCashAccountCommand, AppResponse<Guid>>,
    IRequestHandler<UpdateCashAccountCommand, AppResponse<Guid>>,
    IRequestHandler<GetBankStatementsQuery, AppResponse<IReadOnlyList<BankStatementResponse>>>,
    IRequestHandler<ImportBankStatementCommand, AppResponse<Guid>>,
    IRequestHandler<VoidBankStatementCommand, AppResponse<Guid>>,
    IRequestHandler<GetCashMatchingQuery, AppResponse<CashMatchingResponse>>,
    IRequestHandler<CreateBankMatchesCommand, AppResponse<Guid>>,
    IRequestHandler<UndoBankMatchCommand, AppResponse<Guid>>,
    IRequestHandler<GetCashTransactionsQuery, AppResponse<IReadOnlyList<CashTransactionResponse>>>,
    IRequestHandler<CreateCashTransactionCommand, AppResponse<Guid>>,
    IRequestHandler<PostCashTransactionCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardCashTransactionCommand, AppResponse<Guid>>,
    IRequestHandler<GetCashReconciliationQuery, AppResponse<CashReconciliationResponse>>
{
    private const int CashListLimit = 200;

    public async Task<AppResponse<IReadOnlyList<CashAccountResponse>>> Handle(GetCashAccountsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<CashAccountResponse>>("Set of books not found.");
        }

        var rows = await unit.CashAccounts.ListAsync(query => query.Where(item => item.BookId == request.BookId), ct).ConfigureAwait(false);
        var accountIds = rows.Select(item => item.AccountId).Distinct().ToArray();
        var accounts = await AccountsAsync(request.BookId, accountIds, ct).ConfigureAwait(false);
        var posted = unit.Journals.FindAll().Where(journal => journal.BookId == request.BookId && journal.Status == JournalStatus.Posted)
            .Select(journal => journal.Id);

        var ledger = await unit.JournalLines.ListAsync(query => query
            .Where(line => accountIds.Contains(line.AccountId) && posted.Contains(line.JournalId))
            .GroupBy(line => new { line.AccountId, line.BranchId })
            .Select(group => new { group.Key.AccountId, group.Key.BranchId, Amount = group.Sum(line => line.Debit - line.Credit) }), ct)
            .ConfigureAwait(false);

        var ids = rows.Select(item => item.Id).ToArray();
        var statements = await unit.BankStatements.ListAsync(query => query.Where(item => ids.Contains(item.CashAccountId) && !item.IsVoided)
            .GroupBy(item => item.CashAccountId).Select(group => new { Id = group.Key, ToDate = group.Max(item => item.ToDate) }), ct)
            .ConfigureAwait(false);

        var totals = await unit.BankStatementLines.ListAsync(query => query.Where(item => ids.Contains(item.CashAccountId) && !item.IsVoided)
            .GroupBy(item => item.CashAccountId).Select(group => new { Id = group.Key, Amount = group.Sum(item => item.Amount) }), ct)
            .ConfigureAwait(false);

        var matched = MatchedStatementLines();
        var unmatched = await unit.BankStatementLines.ListAsync(query => query
            .Where(item => ids.Contains(item.CashAccountId) && !item.IsVoided && !matched.Contains(item.Id))
            .GroupBy(item => item.CashAccountId).Select(group => new { Id = group.Key, Count = group.Count() }), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<CashAccountResponse>>(rows.Select(item =>
            {
                DateOnly? statementDate = statements.FirstOrDefault(row => row.Id == item.Id)?.ToDate;
                return new CashAccountResponse(item.Id, item.BookId, item.AccountId, Label(accounts, item.AccountId), item.BranchId, item.Kind.ToString(),
                    item.Name, item.AccountNumber, ToDto(item.Layout), item.IsActive,
                    ledger.Where(row => row.AccountId == item.AccountId && (item.BranchId == null || row.BranchId == item.BranchId)).Sum(row => row.Amount),
                    statementDate, statementDate is null ? null : totals.FirstOrDefault(row => row.Id == item.Id)?.Amount ?? 0m,
                    unmatched.FirstOrDefault(row => row.Id == item.Id)?.Count ?? 0);
            })
            .OrderBy(item => item.Account, StringComparer.Ordinal).ThenBy(item => item.Name, StringComparer.Ordinal).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateCashAccountCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

            if (book is null)
            {
                return Fail("Set of books not found.");
            }

            var accounts = await AccountsAsync(book.Id, [input.AccountId], ct).ConfigureAwait(false);

            if (accounts.GetValueOrDefault(input.AccountId) is not { Type: AccountType.Asset } account)
            {
                return Fail("Register an asset account of this set of books.");
            }

            if (LineError([(input.AccountId, input.BranchId)], accounts, await ActiveBranchesAsync(book, ct).ConfigureAwait(false), true) is { } error)
            {
                return Fail(error);
            }

            if (input.BranchId.HasValue && !account.RequiresBranch)
            {
                return Fail($"Account {account.Code} is shared by all branches, so register it without a branch.");
            }

            if (await unit.CashAccounts.AnyAsync(item => item.AccountId == input.AccountId && item.BranchId == input.BranchId, ct).ConfigureAwait(false))
            {
                return Fail($"Account {account.Code} is already registered{(input.BranchId.HasValue ? " for this branch" : "")}.");
            }

            var kind = Enum.Parse<CashAccountKind>(input.Kind);

            if (kind == CashAccountKind.Cash && input.Layout is not null)
            {
                return Fail("A cash account has no statement layout.");
            }

            var row = new CashAccount(book.Id, input.AccountId, input.BranchId, kind, input.Name, input.AccountNumber, ToLayout(input.Layout), Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.CashAccounts.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(UpdateCashAccountCommand request, CancellationToken ct)
    {
        var located = await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Cash account not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var row = (await unit.CashAccounts.FindByIdAsync(request.Id, ct).ConfigureAwait(false))!;
            var input = request.Request;

            if (row.Kind == CashAccountKind.Cash && input.Layout is not null)
            {
                return Fail("A cash account has no statement layout.");
            }

            if (row.IsActive && !input.IsActive)
            {
                if (await unit.CashTransactions.AnyAsync(item => item.Status == CashTransactionStatus.Draft
                    && (item.CashAccountId == row.Id || item.ToCashAccountId == row.Id), ct).ConfigureAwait(false))
                {
                    return Fail("Post or discard this account's draft transactions first.");
                }

                if (await LedgerBalanceAsync(row, null, ct).ConfigureAwait(false) != 0m)
                {
                    return Fail("Move this account's balance to another account before deactivating it.");
                }
            }

            row.Update(input.Name, input.AccountNumber, ToLayout(input.Layout), input.IsActive, Actor, Now);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<IReadOnlyList<CashTransactionResponse>>> Handle(GetCashTransactionsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<CashTransactionResponse>>("Set of books not found.");
        }

        CashTransactionStatus? status = request.Status is null ? null : Enum.Parse<CashTransactionStatus>(request.Status);
        var rows = await unit.CashTransactions.ListAsync(query => query
            .Where(item => item.BookId == request.BookId && (status == null || item.Status == status)
                && (request.CashAccountId == null || item.CashAccountId == request.CashAccountId || item.ToCashAccountId == request.CashAccountId))
            .OrderByDescending(item => item.TransactionDate).ThenByDescending(item => item.CreatedAt).Take(CashListLimit), ct).ConfigureAwait(false);

        var cash = (await unit.CashAccounts.ListAsync(query => query.Where(item => item.BookId == request.BookId), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => item.Name);

        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.CounterAccountId).OfType<Guid>(), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<CashTransactionResponse>>(rows.Select(item => new CashTransactionResponse(item.Id, item.BookId,
            item.Kind.ToString(), item.CashAccountId, cash.GetValueOrDefault(item.CashAccountId, ""), item.ToCashAccountId,
            item.ToCashAccountId is { } to ? cash.GetValueOrDefault(to) : null, item.CounterAccountId,
            item.CounterAccountId is { } counter ? Label(accounts, counter) : null, item.CounterBranchId, item.TransactionDate, item.Reference,
            item.Narration, item.Amount, item.StatementLineId, item.Status.ToString(), item.CreatedBy, names[item.CreatedBy], item.CreatedAt,
            item.PostedBy, Name(names, item.PostedBy), item.PostedAt, item.JournalId)).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateCashTransactionCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

            if (book is null)
            {
                return Fail("Set of books not found.");
            }

            var row = new CashTransaction(book.Id, Enum.Parse<CashTransactionKind>(input.Kind), input.CashAccountId, input.ToCashAccountId,
                input.CounterAccountId, input.CounterBranchId, input.TransactionDate, input.Reference, input.Narration, input.Amount,
                input.StatementLineId, Actor)
            {
                TenantId = tenant.TenantId
            };

            var (_, error) = await CashLinesAsync(book, row, ct).ConfigureAwait(false);

            if (error is not null)
            {
                return Fail(error);
            }

            var period = await ChoosePeriodAsync(book.Id, row.TransactionDate, false, false, ct).ConfigureAwait(false);

            if (period.Error is not null)
            {
                return Fail(period.Error);
            }

            if (row.StatementLineId is { } lineId)
            {
                if (await unit.CashTransactions.AnyAsync(item => item.StatementLineId == lineId && item.Status == CashTransactionStatus.Draft, ct)
                    .ConfigureAwait(false))
                {
                    return Fail("A draft already explains this statement line. Post or discard it first.");
                }

                if (await ExplainedLineAsync(row, ct).ConfigureAwait(false) is { Error: { } lineError })
                {
                    return Fail(lineError);
                }
            }

            await unit.CashTransactions.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(PostCashTransactionCommand request, CancellationToken ct)
    {
        var located = await unit.CashTransactions.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Cash transaction not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var row = await unit.CashTransactions.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (row is null || row.Status != CashTransactionStatus.Draft)
            {
                return Fail("Only a draft cash transaction can be posted.");
            }

            if (!row.CanPost(Actor))
            {
                return Fail("A cash transaction must be posted by someone other than the person who prepared it.");
            }

            var book = (await BookAsync(row.BookId, ct).ConfigureAwait(false))!;
            var (lines, error) = await CashLinesAsync(book, row, ct).ConfigureAwait(false);

            if (error is not null)
            {
                return Fail(error);
            }

            // The line may have been matched to something else since the draft was prepared.
            var explained = row.StatementLineId is null ? default : await ExplainedLineAsync(row, ct).ConfigureAwait(false);

            if (explained.Error is not null)
            {
                return Fail(explained.Error + " Discard this draft.");
            }

            var source = row.Kind switch
            {
                CashTransactionKind.Receipt => JournalSources.CashReceipt,
                CashTransactionKind.Payment => JournalSources.CashPayment,
                _ => JournalSources.CashTransfer
            };

            var posted = await PostLinesAsync(book, source, row.Id.ToString("D"), row.TransactionDate, $"{row.Reference}: {row.Narration}", lines, false, ct)
                .ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            row.MarkPosted(posted.Data, Actor, Now);

            if (explained.Line is { } line)
            {
                await unit.CompleteAsync(ct).ConfigureAwait(false);
                var cash = explained.Account!;
                var ledgerLine = (await LedgerLinesAsync(cash, query => query.Where(item => item.JournalId == posted.Data), 1, ct).ConfigureAwait(false))[0];
                var match = new BankMatch(book.Id, cash.Id, Actor) { TenantId = tenant.TenantId };
                match.AddStatementLine(line.Id, line.Date, line.Amount);
                match.AddLedgerLine(ledgerLine.Id, ledgerLine.Date, ledgerLine.Amount);
                await unit.BankMatches.CreateAsync(match, ct).ConfigureAwait(false);
            }

            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardCashTransactionCommand request, CancellationToken ct)
    {
        var row = await unit.CashTransactions.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Cash transaction not found.");
        }

        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft cash transaction can be discarded.");
    }

    /// <summary>The journal lines of a transaction, debit first, or why its accounts cannot be used.</summary>
    private async Task<(LedgerLine[] Lines, string? Error)> CashLinesAsync(AccountingBook book, CashTransaction row, CancellationToken ct)
    {
        var registered = await unit.CashAccounts.ListAsync(query => query.Where(item => item.BookId == book.Id), ct).ConfigureAwait(false);
        var from = registered.FirstOrDefault(item => item.Id == row.CashAccountId);
        var to = row.ToCashAccountId is { } toId ? registered.FirstOrDefault(item => item.Id == toId) : null;

        if (from is not { IsActive: true } || (row.ToCashAccountId.HasValue && to is not { IsActive: true }))
        {
            return ([], "Choose active cash accounts of this set of books.");
        }

        if (row.CounterAccountId is { } counterId)
        {
            var accounts = await AccountsAsync(book.Id, [counterId], ct).ConfigureAwait(false);

            if (LineError([(counterId, row.CounterBranchId)], accounts, await ActiveBranchesAsync(book, ct).ConfigureAwait(false), true) is { } error)
            {
                return ([], error);
            }

            if (RegisteredCash(registered, counterId, row.CounterBranchId))
            {
                return ([], $"Account {accounts[counterId].Code} is a registered cash account. Prepare a transfer instead.");
            }
        }

        var own = (from.AccountId, from.BranchId);
        var other = to is null ? (AccountId: row.CounterAccountId!.Value, BranchId: row.CounterBranchId) : (to.AccountId, to.BranchId);
        var (debit, credit) = row.Kind == CashTransactionKind.Receipt ? (own, other) : (other, own);
        return ([new LedgerLine(debit.Item1, debit.Item2, row.Amount, 0m), new LedgerLine(credit.Item1, credit.Item2, 0m, row.Amount)], null);
    }

    /// <summary>The statement line a transaction explains and the cash account it is on, or why the two do not fit.</summary>
    private async Task<(BankStatementLine? Line, CashAccount? Account, string? Error)> ExplainedLineAsync(CashTransaction row, CancellationToken ct)
    {
        var matched = MatchedStatementLines();
        var line = (await unit.BankStatementLines.ListAsync(query => query.Where(item => item.Id == row.StatementLineId && !item.IsVoided
            && !item.IsBroughtForward && !matched.Contains(item.Id)), ct).ConfigureAwait(false)).FirstOrDefault();

        if (line is null || (line.CashAccountId != row.CashAccountId && line.CashAccountId != row.ToCashAccountId))
        {
            return (null, null, "Choose an unmatched statement line of this cash account.");
        }

        return row.EffectOn(line.CashAccountId) == line.Amount
            ? (line, await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == line.CashAccountId, ct).ConfigureAwait(false), null)
            : (null, null, FormattableString.Invariant($"The statement line is {line.Amount:0.00}. The transaction must move the same amount the same way."));
    }

    /// <summary>A registered cash account takes no manual journals, so its ledger holds only documents that can be matched to a statement.</summary>
    private async Task<string?> ManualCashErrorAsync(Guid bookId, string sourceKind, IReadOnlyList<(Guid AccountId, Guid? BranchId)> lines,
        Dictionary<Guid, LedgerAccount> accounts, CancellationToken ct)
    {
        // Opening balances are entered by journal, whatever the account.
        if (sourceKind != JournalSources.Manual)
        {
            return null;
        }

        var registered = await unit.CashAccounts.ListAsync(query => query.Where(item => item.BookId == bookId), ct).ConfigureAwait(false);

        foreach (var (accountId, branchId) in lines)
        {
            if (RegisteredCash(registered, accountId, branchId))
            {
                return $"Account {accounts[accountId].Code} is a registered cash account. Record the money under Cash and Bank.";
            }
        }

        return null;
    }

    private static bool RegisteredCash(List<CashAccount> registered, Guid accountId, Guid? branchId)
    {
        return registered.Exists(item => item.AccountId == accountId && (item.BranchId is null || item.BranchId == branchId));
    }

    private static StatementLayout? ToLayout(StatementLayoutDto? dto)
    {
        static string? Given(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        return dto is null
            ? null
            : new StatementLayout(dto.Delimiter, dto.DateColumn.Trim(), dto.DateFormat.Trim(), dto.DescriptionColumn.Trim(), Given(dto.ReferenceColumn),
                Given(dto.AmountColumn), Given(dto.MoneyInColumn), Given(dto.MoneyOutColumn), Given(dto.StatusColumn), Given(dto.StatusValue));
    }

    private static StatementLayoutDto? ToDto(StatementLayout? layout)
    {
        return layout is null
            ? null
            : new StatementLayoutDto(layout.Delimiter, layout.DateColumn, layout.DateFormat, layout.DescriptionColumn, layout.ReferenceColumn,
                layout.AmountColumn, layout.MoneyInColumn, layout.MoneyOutColumn, layout.StatusColumn, layout.StatusValue);
    }
}
