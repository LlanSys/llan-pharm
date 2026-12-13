using LP.Application.Features.Accounting.Posting;
using LP.Domain.Features.Accounting.Ledger.Entities;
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
    /// A refusal changes nothing; a replay of the same content returns the journal already posted.
    /// </summary>
    private async Task<AppResponse<Guid>> PostAutomaticAsync(AccountingBook book, PostingRequest input, CancellationToken ct)
    {
        var roles = input.Lines.Select(line => line.Role).Distinct(StringComparer.Ordinal).ToArray();
        var mappings = await unit.PostingRoles.ListAsync(query => query.Where(mapping => mapping.BookId == book.Id && roles.Contains(mapping.Role)), ct)
            .ConfigureAwait(false);
        var accountByRole = mappings.ToDictionary(mapping => mapping.Role, mapping => mapping.AccountId, StringComparer.Ordinal);

        if (roles.FirstOrDefault(role => !accountByRole.ContainsKey(role)) is { } missing)
        {
            return Fail($"No account is mapped to posting role {missing}.");
        }

        var lines = input.Lines.Select(line => (AccountId: accountByRole[line.Role], line.BranchId, line.Debit, line.Credit, line.Narration)).ToArray();
        var sourceKind = input.SourceKind.Trim();
        var sourceKey = input.SourceKey.Trim();
        var existing = await unit.Journals.FirstOrDefaultAsync(journal => journal.BookId == book.Id && journal.SourceKind == sourceKind
            && journal.SourceKey == sourceKey, ct).ConfigureAwait(false);

        if (existing is not null)
        {
            return SameOccurrence(existing, input.TransactionDate, input.Narration, lines)
                ? AppResponses.Success(existing.Id)
                : Fail("This source occurrence was already posted with different content.");
        }

        var accounts = await AccountsAsync(book.Id, lines.Select(line => line.AccountId), ct).ConfigureAwait(false);
        var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);

        if (LineError(lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, branches, false) is { } lineError)
        {
            return Fail(lineError);
        }

        var journal = new Journal(book.Id, sourceKind, sourceKey, input.TransactionDate, false, input.Narration, Actor) { TenantId = tenant.TenantId };

        foreach (var line in lines)
        {
            journal.AddLine(line.AccountId, line.BranchId, line.Debit, line.Credit, line.Narration);
        }

        if (journal.BalanceError() is { } balanceError)
        {
            return Fail(balanceError);
        }

        var choice = await ChoosePeriodAsync(book.Id, input.TransactionDate, false, true, ct).ConfigureAwait(false);

        if (choice.Error is not null)
        {
            return Fail(choice.Error);
        }

        await unit.Journals.CreateAsync(journal, ct).ConfigureAwait(false);
        Post(book, journal, choice);
        return AppResponses.Success(journal.Id);
    }

    /// <summary>A replay must repeat the original exactly: date, narration and every line, so a changed source is never hidden.</summary>
    private static bool SameOccurrence(Journal existing, DateOnly transactionDate, string narration,
        IReadOnlyList<(Guid AccountId, Guid? BranchId, decimal Debit, decimal Credit, string? Narration)> lines)
    {
        var posted = existing.Lines.OrderBy(line => line.LineNumber)
            .Select(line => (line.AccountId, line.BranchId, line.Debit, line.Credit, line.Narration));
        var submitted = lines.Select(line => (line.AccountId, line.BranchId, line.Debit, line.Credit,
            string.IsNullOrWhiteSpace(line.Narration) ? null : line.Narration.Trim()));
        return existing.TransactionDate == transactionDate
            && string.Equals(existing.Narration, narration.Trim(), StringComparison.Ordinal)
            && posted.SequenceEqual(submitted);
    }
}
