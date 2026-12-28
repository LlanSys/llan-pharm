using LP.Application.Features.Accounting.Posting;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<Guid>> Handle(SubmitPostingCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var located = await unit.Books.FirstOrDefaultAsync(book => book.LegalOwnerId == input.LegalOwnerId, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("This legal owner has no set of books.");
        }

        return await WriteAsync(located.Id, async () =>
        {
            var book = await BookAsync(located.Id, ct).ConfigureAwait(false);
            var posted = await PostAutomaticAsync(book!, input, ct).ConfigureAwait(false);
            return posted.IsSuccess ? await SaveAsync(posted.Data, ct).ConfigureAwait(false) : posted;
        }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Posts an automatic source occurrence into a book whose lock the caller holds, inside the caller's transaction.
    /// A refusal changes nothing; a replay of the same content returns the journal already posted. Lines the caller has already
    /// resolved to accounts, such as a customer's receivables account, follow the role lines. Tax is checked on the transaction
    /// date unless another is given: a return uses the date of its sale.
    /// </summary>
    private async Task<AppResponse<Guid>> PostAutomaticAsync(AccountingBook book, PostingRequest input, CancellationToken ct,
        IReadOnlyList<LedgerLine>? resolved = null, DateOnly? taxDate = null)
    {
        var roles = input.Lines.Select(line => line.Role).Distinct(StringComparer.Ordinal).ToArray();
        var mappings = await unit.PostingRoles.ListAsync(query => query.Where(mapping => mapping.BookId == book.Id && roles.Contains(mapping.Role)), ct)
            .ConfigureAwait(false);

        var accountByRole = mappings.ToDictionary(mapping => mapping.Role, mapping => mapping.AccountId, StringComparer.Ordinal);

        if (roles.FirstOrDefault(role => !accountByRole.ContainsKey(role)) is { } missing)
        {
            return Fail($"No account is mapped to posting role {missing}.");
        }

        var taxes = await ResolveTaxesAsync(book.Id, input, taxDate ?? input.TransactionDate, ct).ConfigureAwait(false);

        if (taxes.Error is not null)
        {
            return Fail(taxes.Error);
        }

        if (VatTotalsError(input, taxes.Snapshots) is { } vatError)
        {
            return Fail(vatError);
        }

        var lines = input.Lines.Select((line, index) => new LedgerLine(accountByRole[line.Role], line.BranchId, line.Debit, line.Credit,
            line.Narration, taxes.Snapshots[index])).Concat(resolved ?? []).ToArray();

        return await PostLinesAsync(book, input.SourceKind, input.SourceKey, input.TransactionDate, input.Narration, lines, true, ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Posts lines already resolved to accounts as one journal of a source occurrence, in the caller's transaction and under its
    /// book lock. Automatic sources may post late into the first open period; sources prepared by a person may not.
    /// </summary>
    private async Task<AppResponse<Guid>> PostLinesAsync(AccountingBook book, string sourceKind, string sourceKey, DateOnly transactionDate,
        string narration, IReadOnlyList<LedgerLine> lines, bool allowLate, CancellationToken ct)
    {
        var kind = sourceKind.Trim();
        var key = sourceKey.Trim();
        var existing = await unit.Journals.FirstOrDefaultAsync(journal => journal.BookId == book.Id && journal.SourceKind == kind
            && journal.SourceKey == key, ct).ConfigureAwait(false);

        if (existing is not null)
        {
            return SameOccurrence(existing, transactionDate, narration, lines)
                ? AppResponses.Success(existing.Id)
                : Fail("This source occurrence was already posted with different content.");
        }

        var accounts = await AccountsAsync(book.Id, lines.Select(line => line.AccountId), ct).ConfigureAwait(false);
        var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);

        if (LineError(lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, branches, false) is { } lineError)
        {
            return Fail(lineError);
        }

        var journal = new Journal(book.Id, kind, key, transactionDate, false, narration, Actor) { TenantId = tenant.TenantId };

        foreach (var line in lines)
        {
            journal.AddLine(line.AccountId, line.BranchId, line.Debit, line.Credit, line.Narration, line.Tax);
        }

        if (journal.BalanceError() is { } balanceError)
        {
            return Fail(balanceError);
        }

        var choice = await ChoosePeriodAsync(book.Id, transactionDate, false, allowLate, ct).ConfigureAwait(false);

        if (choice.Error is not null)
        {
            return Fail(choice.Error);
        }

        await unit.Journals.CreateAsync(journal, ct).ConfigureAwait(false);
        Post(book, journal, choice);
        return AppResponses.Success(journal.Id);
    }

    /// <summary>
    /// Turns each taxed line's tax into a snapshot after checking it against this book's tax data on a date:
    /// the code exists and is active, the rate is the one in force, the tax is the rounded tax, and a named product is
    /// classified under that code.
    /// </summary>
    private async Task<(TaxSnapshot?[] Snapshots, string? Error)> ResolveTaxesAsync(Guid bookId, PostingRequest input, DateOnly date,
        CancellationToken ct)
    {
        var snapshots = new TaxSnapshot?[input.Lines.Count];
        var taxed = input.Lines.Select((line, index) => (Tax: line.Tax, Index: index)).Where(item => item.Tax is not null).ToArray();

        if (taxed.Length == 0)
        {
            return (snapshots, null);
        }

        var codeIds = taxed.Select(item => item.Tax!.TaxCodeId).Distinct().ToArray();
        var productIds = taxed.Where(item => item.Tax!.ProductId.HasValue).Select(item => item.Tax!.ProductId!.Value).Distinct().ToArray();
        var codes = (await unit.TaxCodes.ListAsync(query => query.Where(code => code.BookId == bookId && codeIds.Contains(code.Id)), ct)
            .ConfigureAwait(false)).ToDictionary(code => code.Id);

        var rates = await unit.TaxRates.ListAsync(query => query.Where(rate => rate.BookId == bookId && codeIds.Contains(rate.TaxCodeId)), ct)
            .ConfigureAwait(false);

        var classes = productIds.Length == 0
            ? []
            : await unit.ProductTaxClasses.ListAsync(query => query.Where(row => row.BookId == bookId && productIds.Contains(row.ProductId)), ct)
                .ConfigureAwait(false);

        foreach (var (tax, index) in taxed)
        {
            if (!codes.TryGetValue(tax!.TaxCodeId, out var code))
            {
                return (snapshots, "Each taxed line needs a tax code of this set of books.");
            }

            if (!code.IsActive)
            {
                return (snapshots, $"Tax code {code.Code} is inactive.");
            }

            if (tax.ProductId is { } productId)
            {
                var classification = ProductTaxClass.InForce(classes.Where(row => row.ProductId == productId), date);

                if (classification is null)
                {
                    return (snapshots, $"Product {productId:D} has no tax code in this set of books on {date:yyyy-MM-dd}. Classify it before posting.");
                }

                if (classification.TaxCodeId != code.Id)
                {
                    return (snapshots, $"Product {productId:D} is classified under a different tax code on {date:yyyy-MM-dd}.");
                }
            }

            var rate = TaxRate.InForce(rates.Where(row => row.TaxCodeId == code.Id), date);

            if (rate is null)
            {
                return (snapshots, $"Tax code {code.Code} has no rate in force on {date:yyyy-MM-dd}.");
            }

            if (rate.RatePercent != tax.RatePercent)
            {
                return (snapshots, $"Tax code {code.Code} is {rate.RatePercent:0.####}% on {date:yyyy-MM-dd}, not {tax.RatePercent:0.####}%.");
            }

            if (!rate.Matches(tax.TaxableAmount, tax.TaxAmount, tax.TaxInclusive))
            {
                var basis = tax.TaxInclusive ? "the tax included in its price" : "its taxable amount";
                return (snapshots, $"The tax on a {code.Code} line is not {basis} at {rate.RatePercent:0.####}% with {rate.Rounding} rounding.");
            }

            snapshots[index] = new TaxSnapshot(code.Id, code.Code, tax.Direction, rate.RatePercent, rate.Rounding, tax.TaxableAmount,
                tax.TaxAmount, tax.Direction == TaxDirection.Input && code.InputRecoverable, tax.ProductId, tax.TaxInclusive);
        }

        return (snapshots, null);
    }

    /// <summary>
    /// The VAT lines of a posting must carry exactly the tax its taxed lines declare: output tax to the VAT output role and
    /// recoverable input tax to the VAT input role. Input tax that cannot be claimed stays in the cost line.
    /// </summary>
    private static string? VatTotalsError(PostingRequest input, IReadOnlyList<TaxSnapshot?> snapshots)
    {
        decimal output = 0, recoverable = 0, outputLines = 0, inputLines = 0;

        for (var index = 0; index < input.Lines.Count; index++)
        {
            var line = input.Lines[index];

            if (snapshots[index] is { } tax)
            {
                var signed = TaxSnapshot.Sign(tax.Direction, line.Debit, line.Credit) * tax.TaxAmount;

                if (tax.Direction == TaxDirection.Output)
                {
                    output += signed;
                }
                else if (tax.Recoverable)
                {
                    recoverable += signed;
                }
            }

            if (string.Equals(line.Role, PostingRoles.VatOutput, StringComparison.Ordinal))
            {
                outputLines += line.Credit - line.Debit;
            }
            else if (string.Equals(line.Role, PostingRoles.VatInput, StringComparison.Ordinal))
            {
                inputLines += line.Debit - line.Credit;
            }
        }

        if (outputLines != output)
        {
            return $"The VAT output lines ({outputLines:0.00}) must equal the output tax of the taxed lines ({output:0.00}).";
        }

        return inputLines != recoverable
            ? $"The VAT input lines ({inputLines:0.00}) must equal the recoverable input tax of the taxed lines ({recoverable:0.00})."
            : null;
    }

    /// <summary>A replay must repeat the original exactly: date, narration and every line with its tax, so a changed source is never hidden.</summary>
    private static bool SameOccurrence(Journal existing, DateOnly transactionDate, string narration, IReadOnlyList<LedgerLine> lines)
    {
        var posted = existing.Lines.OrderBy(line => line.LineNumber)
            .Select(line => new LedgerLine(line.AccountId, line.BranchId, line.Debit, line.Credit, line.Narration, line.Tax));

        var submitted = lines.Select(line => line with
        {
            Narration = string.IsNullOrWhiteSpace(line.Narration) ? null : line.Narration.Trim()
        });

        return existing.TransactionDate == transactionDate
            && string.Equals(existing.Narration, narration.Trim(), StringComparison.Ordinal)
            && posted.SequenceEqual(submitted);
    }

    /// <summary>A journal line resolved to its account.</summary>
    private sealed record LedgerLine(Guid AccountId, Guid? BranchId, decimal Debit, decimal Credit, string? Narration = null, TaxSnapshot? Tax = null);
}
