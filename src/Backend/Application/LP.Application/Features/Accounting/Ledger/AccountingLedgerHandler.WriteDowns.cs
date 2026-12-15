using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Stock;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Stock.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    private const string WriteDownSource = "StockWriteDown";

    public async Task<AppResponse<IReadOnlyList<WriteDownResponse>>> Handle(GetWriteDownsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<WriteDownResponse>>("Set of books not found.");
        }

        var rows = await unit.WriteDowns.ListAsync(query => query.Where(item => item.BookId == request.BookId)
            .OrderByDescending(item => item.CreatedAt).Take(200), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<WriteDownResponse>>(rows.Select(item => new WriteDownResponse(item.Id, item.BookId,
            item.BranchId, item.ProductId, item.Product, item.Amount, item.TransactionDate, item.Reason, item.Status.ToString(),
            item.CreatedBy, names[item.CreatedBy], item.CreatedAt, item.PostedBy, Name(names, item.PostedBy), item.PostedAt, item.JournalId)).ToArray());
    }

    public async Task<AppResponse<Guid>> Handle(CreateWriteDownCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return Fail("Set of books not found.");
        }

        var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);

        if (!branches.Contains(input.BranchId))
        {
            return Fail("Choose an active branch of this legal owner.");
        }

        var valuation = await unit.ProductValuations.FirstOrDefaultAsync(row => row.LegalOwnerId == book.LegalOwnerId
            && row.ProductId == input.ProductId, ct).ConfigureAwait(false);

        if (valuation is null)
        {
            return Fail("This product has no valued stock to write down.");
        }

        if (valuation.State.WriteDown(input.Amount).Error is { } error)
        {
            return Fail(error);
        }

        var held = await BranchQuantitiesAsync(book.LegalOwnerId, input.BranchId, ct).ConfigureAwait(false);

        if (held.GetValueOrDefault((input.BranchId, input.ProductId)) <= 0)
        {
            return Fail("This branch holds none of that product. Write stock down at the branch that holds it.");
        }

        var row = new StockWriteDown(book.Id, book.LegalOwnerId, input.BranchId, input.ProductId, valuation.Product, input.Amount,
            input.TransactionDate, input.Reason, Actor) { TenantId = tenant.TenantId };
        await unit.WriteDowns.CreateAsync(row, ct).ConfigureAwait(false);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(PostWriteDownCommand request, CancellationToken ct)
    {
        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockStockValuationAsync(ct).ConfigureAwait(false);
            var row = await unit.WriteDowns.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("Write-down not found.");
            }

            if (row.Status != WriteDownStatus.Draft)
            {
                return Fail("Only a draft write-down can be posted.");
            }

            if (!row.CanPost(Actor))
            {
                return Fail("A write-down must be posted by someone other than the person who prepared it.");
            }

            var book = await BookAsync(row.BookId, ct).ConfigureAwait(false);
            await unit.LockBookAsync(row.BookId, ct).ConfigureAwait(false);

            if (await HasOpenStockPostingsAsync(row.LegalOwnerId, row.ProductId, ct).ConfigureAwait(false))
            {
                return Fail("Stock postings for this product are still open. Resolve them so the write-down applies to the current value.");
            }

            var valuation = await unit.ProductValuations.FirstOrDefaultAsync(item => item.LegalOwnerId == row.LegalOwnerId
                && item.ProductId == row.ProductId, ct).ConfigureAwait(false);
            var result = valuation?.State.WriteDown(row.Amount);

            if (valuation is null || result is null || result.Value.Error is not null)
            {
                return Fail(result?.Error ?? "This product has no valued stock to write down.");
            }

            var posting = new PostingRequest(row.LegalOwnerId, WriteDownSource, row.Id.ToString("D"), row.TransactionDate,
                $"Stock write-down: {Clip(row.Product, 200)}. {Clip(row.Reason, 250)}",
                [
                    new PostingLine(PostingRoles.StockWriteDown, row.BranchId, row.Amount, 0m),
                    new PostingLine(PostingRoles.Inventory, row.BranchId, 0m, row.Amount)
                ]);
            var posted = await PostAutomaticAsync(book!, posting, ct).ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            valuation.Apply(result.Value.State, valuation.Product, Actor, Now);
            await unit.ProductValuations.UpdateAsync(valuation, ct).ConfigureAwait(false);
            row.MarkPosted(posted.Data, Actor, Now);
            return AppResponses.Success(row.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardWriteDownCommand request, CancellationToken ct)
    {
        var row = await unit.WriteDowns.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Write-down not found.");
        }

        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft write-down can be discarded.");
    }

    private async Task<bool> HasOpenStockPostingsAsync(Guid owner, Guid productId, CancellationToken ct)
    {
        var items = unit.StockPostings.FindAll().Where(item => item.LegalOwnerId == owner
            && (item.Status == StockPostingStatus.Pending || item.Status == StockPostingStatus.Failed));
        return (await unit.StockPostingLines.ListAsync(query => query
            .Join(items, line => line.ItemId, item => item.Id, (line, item) => line)
            .Where(line => line.ProductId == productId)
            .Select(line => line.Id)
            .Take(1), ct).ConfigureAwait(false)).Count > 0;
    }
}
