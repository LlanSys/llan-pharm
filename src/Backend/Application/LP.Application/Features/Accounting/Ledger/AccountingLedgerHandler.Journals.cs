using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<LedgerPage<JournalSummaryResponse>>> Handle(GetJournalsQuery request, CancellationToken ct)
    {
        JournalStatus? status = request.Status is null ? null : Enum.Parse<JournalStatus>(request.Status);
        var rows = await unit.Journals.ListAsync(query => query
            .Where(journal => journal.BookId == request.BookId && (status == null || journal.Status == status))
            .OrderByDescending(journal => journal.Id)
            .Skip(request.Page * PageSize)
            .Take(PageSize + 1)
            .Select(journal => new JournalSummaryResponse(journal.Id, journal.Number, journal.SourceKind, journal.SourceKey,
                journal.TransactionDate, journal.PostingDate, journal.Status.ToString(), journal.Narration,
                journal.Lines.Sum(line => line.Debit), journal.IsLate, journal.IsAdjustment, journal.CreatedBy, "", journal.PostedBy,
                null, journal.ReversalOfId, journal.ReversedById)), ct).ConfigureAwait(false);

        var page = rows.Take(PageSize).ToArray();
        var names = await NamesAsync(page.SelectMany(row => new[] { row.CreatedBy, row.PostedBy }), ct).ConfigureAwait(false);
        return AppResponses.Success(new LedgerPage<JournalSummaryResponse>(
            page.Select(row => row with { CreatedByName = names[row.CreatedBy], PostedByName = Name(names, row.PostedBy) }).ToArray(),
            rows.Count > PageSize));
    }

    public async Task<AppResponse<JournalResponse>> Handle(GetJournalQuery request, CancellationToken ct)
    {
        var journal = await unit.Journals.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (journal is null)
        {
            return AppResponses.Failure<JournalResponse>("The journal was not found.");
        }

        var accounts = await AccountsAsync(journal.BookId, journal.Lines.Select(line => line.AccountId), ct).ConfigureAwait(false);
        var lines = journal.Lines.OrderBy(line => line.LineNumber)
            .Select(line => new JournalLineResponse(line.LineNumber, line.AccountId, accounts[line.AccountId].Code,
                accounts[line.AccountId].Name, line.BranchId, line.Debit, line.Credit, line.Narration, line.TaxCode,
                line.TaxDirection?.ToString(), line.TaxRatePercent, line.TaxableAmount, line.TaxAmount, line.TaxInclusive))
            .ToArray();

        var names = await NamesAsync([journal.CreatedBy, journal.PostedBy], ct).ConfigureAwait(false);
        return AppResponses.Success(new JournalResponse(Summary(journal, names), lines));
    }

    public Task<AppResponse<Guid>> Handle(CreateJournalCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

            if (book is null)
            {
                return Fail("Choose an existing set of books.");
            }

            var accounts = await AccountsAsync(book.Id, input.Lines.Select(line => line.AccountId), ct).ConfigureAwait(false);
            var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);

            if (LineError(input.Lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, branches, true) is { } lineError)
            {
                return Fail(lineError);
            }

            if (await ManualCashErrorAsync(book.Id, input.Kind, input.Lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, ct)
                .ConfigureAwait(false) is { } cashError)
            {
                return Fail(cashError);
            }

            var journal = new Journal(book.Id, input.Kind, null, input.TransactionDate, input.IsAdjustment, input.Narration, Actor)
            {
                TenantId = tenant.TenantId
            };

            foreach (var line in input.Lines)
            {
                journal.AddLine(line.AccountId, line.BranchId, line.Debit, line.Credit, line.Narration);
            }

            if (journal.BalanceError() is { } balanceError)
            {
                return Fail(balanceError);
            }

            await unit.Journals.CreateAsync(journal, ct).ConfigureAwait(false);
            return await SaveAsync(journal.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(PostJournalCommand request, CancellationToken ct)
    {
        var current = await unit.Journals.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (current is null)
        {
            return Fail("The journal was not found.");
        }

        return await WriteAsync(current.BookId, async () =>
        {
            var journal = await unit.Journals.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (journal is null || journal.Status != JournalStatus.Draft || !JournalSources.IsPreparedByPerson(journal.SourceKind))
            {
                return Fail("Only a draft manual journal can be posted.");
            }

            if (string.Equals(journal.CreatedBy, Actor, StringComparison.Ordinal))
            {
                return Fail("A second person must post a journal you prepared.");
            }

            var book = await BookAsync(journal.BookId, ct).ConfigureAwait(false);
            var accounts = await AccountsAsync(journal.BookId, journal.Lines.Select(line => line.AccountId), ct).ConfigureAwait(false);
            var branches = await ActiveBranchesAsync(book!, ct).ConfigureAwait(false);

            if (LineError(journal.Lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, branches, true) is { } lineError)
            {
                return Fail(lineError);
            }

            if (await ManualCashErrorAsync(journal.BookId, journal.SourceKind, journal.Lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, ct)
                .ConfigureAwait(false) is { } cashError)
            {
                return Fail(cashError);
            }

            var choice = await ChoosePeriodAsync(journal.BookId, journal.TransactionDate, journal.IsAdjustment, false, ct).ConfigureAwait(false);

            if (choice.Error is not null)
            {
                return Fail(choice.Error);
            }

            Post(book!, journal, choice);
            return await SaveAsync(journal.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardJournalCommand request, CancellationToken ct)
    {
        var current = await unit.Journals.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (current is null)
        {
            return Fail("The journal was not found.");
        }

        return await WriteAsync(current.BookId, async () =>
        {
            var journal = await unit.Journals.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (journal is null || !journal.Discard(Actor, Now))
            {
                return Fail("Only a draft journal can be discarded.");
            }

            return await SaveAsync(journal.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(ReverseJournalCommand request, CancellationToken ct)
    {
        var current = await unit.Journals.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (current is null)
        {
            return Fail("The journal was not found.");
        }

        return await WriteAsync(current.BookId, async () =>
        {
            var journal = await unit.Journals.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (journal is null || journal.Status != JournalStatus.Posted || journal.ReversedById.HasValue || journal.ReversalOfId.HasValue
                || !JournalSources.IsPreparedByPerson(journal.SourceKind))
            {
                return Fail("Only a posted manual journal that has not been reversed can be reversed. Automatic postings are corrected by their source.");
            }

            var choice = await ChoosePeriodAsync(journal.BookId, request.Request.TransactionDate, false, false, ct).ConfigureAwait(false);

            if (choice.Error is not null)
            {
                return Fail(choice.Error);
            }

            var book = await BookAsync(journal.BookId, ct).ConfigureAwait(false);
            var reversal = journal.CreateReversal(request.Request.TransactionDate,
                $"Reversal of journal {journal.Number}: {request.Request.Reason.Trim()}", Actor);

            await unit.Journals.CreateAsync(reversal, ct).ConfigureAwait(false);
            Post(book!, reversal, choice);
            journal.MarkReversed(reversal.Id, Actor, Now);
            return await SaveAsync(reversal.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    private static JournalSummaryResponse Summary(Journal journal, IReadOnlyDictionary<string, string> names)
    {
        return new JournalSummaryResponse(journal.Id, journal.Number, journal.SourceKind, journal.SourceKey, journal.TransactionDate,
            journal.PostingDate, journal.Status.ToString(), journal.Narration, journal.TotalDebit, journal.IsLate, journal.IsAdjustment,
            journal.CreatedBy, names[journal.CreatedBy], journal.PostedBy, Name(names, journal.PostedBy), journal.ReversalOfId,
            journal.ReversedById);
    }
}
