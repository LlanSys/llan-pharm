using LP.Application.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<VatSummaryResponse>> Handle(GetVatSummaryQuery request, CancellationToken ct)
    {
        var period = await unit.Periods.FirstOrDefaultAsync(item => item.Id == request.PeriodId && item.BookId == request.BookId, ct)
            .ConfigureAwait(false);

        if (period is null || await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<VatSummaryResponse>("Choose a period of this set of books.");
        }

        var vat = await VatAccountsAsync(request.BookId, ct).ConfigureAwait(false);

        if (vat.Error is not null)
        {
            return AppResponses.Failure<VatSummaryResponse>(vat.Error);
        }

        var periodId = period.Id;
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == request.BookId && journal.Status == JournalStatus.Posted
            && journal.PeriodId == periodId);
        var taxed = await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .Where(line => line.TaxCodeId != null), ct).ConfigureAwait(false);
        var rows = taxed
            .Select(line => (Tax: line.Tax!, Sign: TaxSnapshot.Sign(line.TaxDirection!.Value, line.Debit, line.Credit)))
            .GroupBy(item => (item.Tax.Code, item.Tax.Direction, item.Tax.RatePercent, item.Tax.Recoverable))
            .Select(group => new VatSummaryRow(group.Key.Code, group.Key.Direction.ToString(), group.Key.RatePercent, group.Key.Recoverable,
                group.Sum(item => item.Sign * item.Tax.TaxableAmount), group.Sum(item => item.Sign * item.Tax.TaxAmount), group.Count()))
            .OrderBy(row => row.Direction, StringComparer.Ordinal).ThenBy(row => row.TaxCode, StringComparer.Ordinal).ThenBy(row => row.RatePercent)
            .ToArray();
        var outputTax = rows.Where(row => row.Direction == nameof(TaxDirection.Output)).Sum(row => row.TaxAmount);
        var recoverable = rows.Where(row => row.Direction == nameof(TaxDirection.Input) && row.Recoverable).Sum(row => row.TaxAmount);
        var notRecoverable = rows.Where(row => row.Direction == nameof(TaxDirection.Input) && !row.Recoverable).Sum(row => row.TaxAmount);

        var adjustments = await unit.VatAdjustments.ListAsync(query => query.Where(item => item.BookId == request.BookId
            && item.Status == VatDocumentStatus.Posted && journals.Any(journal => journal.Id == item.JournalId)), ct).ConfigureAwait(false);
        var outputAdjustments = adjustments.Where(item => item.Side == TaxDirection.Output).Sum(item => item.SignedAmount);
        var inputAdjustments = adjustments.Where(item => item.Side == TaxDirection.Input).Sum(item => item.SignedAmount);

        // Settlements move balances out of the control accounts; the movement that VAT explains is everything else.
        var accounts = new[] { vat.Output, vat.Input };
        var movement = await unit.JournalLines.ListAsync(query => query
            .Join(journals.Where(journal => journal.SourceKind != JournalSources.VatSettlement), line => line.JournalId, journal => journal.Id,
                (line, journal) => line)
            .Where(line => accounts.Contains(line.AccountId))
            .GroupBy(line => line.AccountId)
            .Select(group => new { AccountId = group.Key, Debit = group.Sum(line => line.Debit), Credit = group.Sum(line => line.Credit) }), ct)
            .ConfigureAwait(false);
        var outputMovement = movement.Where(item => item.AccountId == vat.Output).Sum(item => item.Credit - item.Debit);
        var inputMovement = movement.Where(item => item.AccountId == vat.Input).Sum(item => item.Debit - item.Credit);

        var (outputBalance, inputBalance) = await VatBalancesAsync(request.BookId, vat, period, ct).ConfigureAwait(false);
        var settlement = await unit.VatSettlements.FirstOrDefaultAsync(item => item.BookId == request.BookId && item.PeriodId == periodId
            && item.Status != VatDocumentStatus.Discarded, ct).ConfigureAwait(false);
        var names = await NamesAsync([settlement?.CreatedBy, settlement?.PostedBy], ct).ConfigureAwait(false);
        return AppResponses.Success(new VatSummaryResponse(request.BookId, period.Id, period.Year, period.Number, period.StartDate, period.EndDate,
            rows, outputTax, recoverable, notRecoverable, outputAdjustments, inputAdjustments, outputMovement, inputMovement,
            outputMovement - outputTax - outputAdjustments, inputMovement - recoverable - inputAdjustments, outputBalance, inputBalance,
            outputBalance - inputBalance, settlement is null ? null : Settlement(settlement, names)));
    }

    public async Task<AppResponse<IReadOnlyList<VatSettlementResponse>>> Handle(GetVatSettlementsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<VatSettlementResponse>>("Set of books not found.");
        }

        var rows = await unit.VatSettlements.ListAsync(query => query.Where(item => item.BookId == request.BookId)
            .OrderByDescending(item => item.Year).ThenByDescending(item => item.PeriodNumber).ThenByDescending(item => item.CreatedAt).Take(200), ct)
            .ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<VatSettlementResponse>>(rows.Select(item => Settlement(item, names)).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(PrepareVatSettlementCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var period = await unit.Periods.FirstOrDefaultAsync(item => item.Id == input.PeriodId && item.BookId == input.BookId, ct)
                .ConfigureAwait(false);

            if (period is null || await BookAsync(input.BookId, ct).ConfigureAwait(false) is null)
            {
                return Fail("Choose a period of this set of books.");
            }

            if (period.IsAdjustment)
            {
                return Fail("VAT is settled by month. Period 13 holds year-end adjustments only.");
            }

            if (!period.IsOpen)
            {
                return Fail($"Period {period.Number} of {period.Year} is {period.Status.ToString().ToLowerInvariant()}. Settle VAT before closing the period.");
            }

            if (await unit.VatSettlements.AnyAsync(item => item.BookId == input.BookId && item.PeriodId == period.Id
                && item.Status != VatDocumentStatus.Discarded, ct).ConfigureAwait(false))
            {
                return Fail("This period already has a VAT settlement. Discard the draft to prepare it again.");
            }

            var vat = await VatAccountsAsync(input.BookId, ct).ConfigureAwait(false);

            if (vat.Error is not null)
            {
                return Fail(vat.Error);
            }

            var (output, inputVat) = await VatBalancesAsync(input.BookId, vat, period, ct).ConfigureAwait(false);

            if (output == 0 && inputVat == 0)
            {
                return Fail("There is no VAT to settle at the end of this period.");
            }

            var row = new VatSettlement(input.BookId, period.Id, period.Year, period.Number, period.EndDate, output, inputVat, Actor)
            {
                TenantId = tenant.TenantId
            };
            await unit.VatSettlements.CreateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(PostVatSettlementCommand request, CancellationToken ct)
    {
        var located = await unit.VatSettlements.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("VAT settlement not found.");
        }

        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(located.BookId, ct).ConfigureAwait(false);
            var row = await unit.VatSettlements.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (row is null || row.Status != VatDocumentStatus.Draft)
            {
                return Fail("Only a draft VAT settlement can be posted.");
            }

            if (!row.CanPost(Actor))
            {
                return Fail("A VAT settlement must be posted by someone other than the person who prepared it.");
            }

            var book = await BookAsync(row.BookId, ct).ConfigureAwait(false);
            var period = await unit.Periods.FirstOrDefaultAsync(item => item.Id == row.PeriodId, ct).ConfigureAwait(false);
            var vat = await VatAccountsAsync(row.BookId, ct).ConfigureAwait(false);

            if (vat.Error is not null)
            {
                return Fail(vat.Error);
            }

            var (output, input) = await VatBalancesAsync(row.BookId, vat, period!, ct).ConfigureAwait(false);

            if (output != row.OutputBalance || input != row.InputBalance)
            {
                return Fail($"The VAT balances changed since this settlement was prepared (output {output:0.00}, input {input:0.00} now). "
                    + "Discard it and prepare it again.");
            }

            var lines = VatSettlement.Lines(output, input).Select(line => new LedgerLine(line.Side switch
            {
                VatSettlementSide.Output => vat.Output,
                VatSettlementSide.Input => vat.Input,
                _ => vat.Payable
            }, null, line.Debit, line.Credit)).ToArray();
            var posted = await PostLinesAsync(book!, JournalSources.VatSettlement, row.PeriodId.ToString("D"), row.PeriodEnd,
                $"VAT settlement for period {row.PeriodNumber} of {row.Year}", lines, false, ct).ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            row.MarkPosted(posted.Data, Actor, Now);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardVatSettlementCommand request, CancellationToken ct)
    {
        var row = await unit.VatSettlements.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("VAT settlement not found.");
        }

        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft VAT settlement can be discarded.");
    }

    public async Task<AppResponse<IReadOnlyList<VatAdjustmentResponse>>> Handle(GetVatAdjustmentsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<VatAdjustmentResponse>>("Set of books not found.");
        }

        var rows = await unit.VatAdjustments.ListAsync(query => query.Where(item => item.BookId == request.BookId)
            .OrderByDescending(item => item.CreatedAt).Take(200), ct).ConfigureAwait(false);
        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.CounterAccountId), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<VatAdjustmentResponse>>(rows.Select(item => new VatAdjustmentResponse(item.Id, item.BookId,
            item.Side.ToString(), item.Increase, item.Amount, item.CounterAccountId,
            accounts.TryGetValue(item.CounterAccountId, out var account) ? $"{account.Code} {account.Name}" : "", item.BranchId,
            item.TransactionDate, item.Reason, item.Status.ToString(), item.CreatedBy, names[item.CreatedBy], item.CreatedAt,
            item.PostedBy, Name(names, item.PostedBy), item.PostedAt, item.JournalId)).ToArray());
    }

    public async Task<AppResponse<Guid>> Handle(CreateVatAdjustmentCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return Fail("Set of books not found.");
        }

        if (await CounterAccountErrorAsync(book, input.CounterAccountId, input.BranchId, ct).ConfigureAwait(false) is { } error)
        {
            return Fail(error);
        }

        var row = new VatAdjustment(book.Id, Enum.Parse<TaxDirection>(input.Side), input.Increase, input.Amount, input.CounterAccountId,
            input.BranchId, input.TransactionDate, input.Reason, Actor) { TenantId = tenant.TenantId };
        await unit.VatAdjustments.CreateAsync(row, ct).ConfigureAwait(false);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(PostVatAdjustmentCommand request, CancellationToken ct)
    {
        var located = await unit.VatAdjustments.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("VAT adjustment not found.");
        }

        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(located.BookId, ct).ConfigureAwait(false);
            var row = await unit.VatAdjustments.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (row is null || row.Status != VatDocumentStatus.Draft)
            {
                return Fail("Only a draft VAT adjustment can be posted.");
            }

            if (!row.CanPost(Actor))
            {
                return Fail("A VAT adjustment must be posted by someone other than the person who prepared it.");
            }

            var book = await BookAsync(row.BookId, ct).ConfigureAwait(false);

            if (await CounterAccountErrorAsync(book!, row.CounterAccountId, row.BranchId, ct).ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            var vat = await VatAccountsAsync(row.BookId, ct).ConfigureAwait(false);

            if (vat.Error is not null)
            {
                return Fail(vat.Error);
            }

            var account = row.Side == TaxDirection.Output ? vat.Output : vat.Input;
            LedgerLine[] lines =
            [
                new(account, null, row.VatLine.Debit, row.VatLine.Credit),
                new(row.CounterAccountId, row.BranchId, row.CounterLine.Debit, row.CounterLine.Credit)
            ];
            var direction = row.Increase ? "increase" : "decrease";
            var posted = await PostLinesAsync(book!, JournalSources.VatAdjustment, row.Id.ToString("D"), row.TransactionDate,
                $"VAT {row.Side.ToString().ToLowerInvariant()} {direction}: {Clip(row.Reason, 400)}", lines, false, ct).ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            row.MarkPosted(posted.Data, Actor, Now);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardVatAdjustmentCommand request, CancellationToken ct)
    {
        var row = await unit.VatAdjustments.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("VAT adjustment not found.");
        }

        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft VAT adjustment can be discarded.");
    }

    /// <summary>The counter side of a VAT adjustment is an ordinary account: never a control account, with its branch rule met.</summary>
    private async Task<string?> CounterAccountErrorAsync(AccountingBook book, Guid accountId, Guid? branchId, CancellationToken ct)
    {
        var accounts = await AccountsAsync(book.Id, [accountId], ct).ConfigureAwait(false);
        var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);
        return LineError([(accountId, branchId)], accounts, branches, true);
    }

    private async Task<VatAccounts> VatAccountsAsync(Guid bookId, CancellationToken ct)
    {
        string[] roles = [PostingRoles.VatOutput, PostingRoles.VatInput, PostingRoles.VatPayable];
        var mapped = (await unit.PostingRoles.ListAsync(query => query.Where(mapping => mapping.BookId == bookId && roles.Contains(mapping.Role)), ct)
            .ConfigureAwait(false)).ToDictionary(mapping => mapping.Role, mapping => mapping.AccountId, StringComparer.Ordinal);

        return roles.FirstOrDefault(role => !mapped.ContainsKey(role)) is { } missing
            ? new VatAccounts(default, default, default, $"No account is mapped to posting role {missing}.")
            : new VatAccounts(mapped[PostingRoles.VatOutput], mapped[PostingRoles.VatInput], mapped[PostingRoles.VatPayable], null);
    }

    /// <summary>
    /// VAT output (credit positive) and VAT input (debit positive) at a period end, leaving out that period's own settlement so
    /// the figures are the ones the settlement moves.
    /// </summary>
    private async Task<(decimal Output, decimal Input)> VatBalancesAsync(Guid bookId, VatAccounts vat, FiscalPeriod period, CancellationToken ct)
    {
        var end = period.EndDate;
        var key = period.Id.ToString("D");
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == bookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= end && !(journal.SourceKind == JournalSources.VatSettlement && journal.SourceKey == key));
        var accounts = new[] { vat.Output, vat.Input };
        var totals = await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .Where(line => accounts.Contains(line.AccountId))
            .GroupBy(line => line.AccountId)
            .Select(group => new { AccountId = group.Key, Debit = group.Sum(line => line.Debit), Credit = group.Sum(line => line.Credit) }), ct)
            .ConfigureAwait(false);
        return (totals.Where(item => item.AccountId == vat.Output).Sum(item => item.Credit - item.Debit),
            totals.Where(item => item.AccountId == vat.Input).Sum(item => item.Debit - item.Credit));
    }

    private static VatSettlementResponse Settlement(VatSettlement item, IReadOnlyDictionary<string, string> names)
    {
        return new VatSettlementResponse(item.Id, item.BookId, item.PeriodId, item.Year, item.PeriodNumber, item.PeriodEnd, item.OutputBalance,
            item.InputBalance, item.NetPayable, item.Status.ToString(), item.CreatedBy, names[item.CreatedBy], item.CreatedAt, item.PostedBy,
            Name(names, item.PostedBy), item.PostedAt, item.JournalId);
    }

    private sealed record VatAccounts(Guid Output, Guid Input, Guid Payable, string? Error);
}
