using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<IReadOnlyList<LegalOwnerOptionResponse>>> Handle(GetLegalOwnerOptionsQuery request, CancellationToken ct)
    {
        var owners = await directory.ListLegalOwnersAsync(ct).ConfigureAwait(false);
        var books = await unit.Books.ListAsync(query => query.Select(book => new { book.Id, book.LegalOwnerId }), ct).ConfigureAwait(false);
        var bookByOwner = books.ToDictionary(book => book.LegalOwnerId, book => book.Id);
        IReadOnlyList<LegalOwnerOptionResponse> rows = owners
            .Select(owner => new LegalOwnerOptionResponse(owner.Id, owner.Code, owner.Name, owner.Currency,
                bookByOwner.TryGetValue(owner.Id, out var bookId) ? bookId : null))
            .ToArray();
        return AppResponses.Success(rows);
    }

    public async Task<AppResponse<IReadOnlyList<BookResponse>>> Handle(GetBooksQuery request, CancellationToken ct)
    {
        IReadOnlyList<BookResponse> rows = await unit.Books.ListAsync(query => query.OrderBy(book => book.Code)
            .Select(book => new BookResponse(book.Id, book.LegalOwnerId, book.Code, book.Name, book.Currency, book.LastJournalNumber)), ct)
            .ConfigureAwait(false);
        return AppResponses.Success(rows);
    }

    public async Task<AppResponse<IReadOnlyList<BranchOptionResponse>>> Handle(GetBranchOptionsQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<IReadOnlyList<BranchOptionResponse>>("Choose an existing set of books.");
        }

        var branches = await directory.ListBranchesAsync(book.LegalOwnerId, ct).ConfigureAwait(false);
        IReadOnlyList<BranchOptionResponse> rows = branches
            .Select(branch => new BranchOptionResponse(branch.Id, branch.Code, branch.Name, branch.IsActive))
            .ToArray();
        return AppResponses.Success(rows);
    }

    public Task<AppResponse<Guid>> Handle(CreateBookCommand request, CancellationToken ct)
    {
        // Book creation is serialized per tenant: the empty identifier stands for "no book yet".
        return WriteAsync(Guid.Empty, async () =>
        {
            var owner = await directory.FindLegalOwnerAsync(request.Request.LegalOwnerId, ct).ConfigureAwait(false);

            if (owner is null)
            {
                return Fail("Choose an existing legal owner.");
            }

            if (await unit.Books.AnyAsync(book => book.LegalOwnerId == owner.Id, ct).ConfigureAwait(false))
            {
                return Fail("This legal owner already has a set of books.");
            }

            var code = request.Request.Code.Trim().ToUpperInvariant();

            if (await unit.Books.AnyAsync(book => book.Code == code, ct).ConfigureAwait(false))
            {
                return Fail("Another set of books already uses this code.");
            }

            var setup = LedgerSetup.Create(tenant.TenantId, owner.Id, code, owner.Name, owner.Currency, request.Request.FirstYear, Actor);
            var book = setup.Book;
            await unit.Books.CreateAsync(book, ct).ConfigureAwait(false);

            foreach (var account in setup.Accounts)
            {
                await unit.Accounts.CreateAsync(account, ct).ConfigureAwait(false);
            }

            foreach (var role in setup.Roles)
            {
                await unit.PostingRoles.CreateAsync(role, ct).ConfigureAwait(false);
            }

            await unit.FiscalYears.CreateAsync(setup.Year, ct).ConfigureAwait(false);

            foreach (var period in setup.Periods)
            {
                await unit.Periods.CreateAsync(period, ct).ConfigureAwait(false);
            }

            return await SaveAsync(book.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    private async Task<FiscalYear> AddFiscalYearAsync(Guid bookId, int year, CancellationToken ct)
    {
        var fiscalYear = LedgerSetup.OpenYear(tenant.TenantId, bookId, year, Actor, out var periods);
        await unit.FiscalYears.CreateAsync(fiscalYear, ct).ConfigureAwait(false);

        foreach (var period in periods)
        {
            await unit.Periods.CreateAsync(period, ct).ConfigureAwait(false);
        }

        return fiscalYear;
    }
}
