using LP.Application.Features.Accounting.Stock;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Stock.Enums;
using LP.Domain.Features.Operations.Contracts;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Stock.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<LedgerPage<StockPostingResponse>>> Handle(GetStockPostingsQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<LedgerPage<StockPostingResponse>>("Set of books not found.");
        }

        var owner = book.LegalOwnerId;
        var filter = request.Status;
        var rows = await unit.StockPostings.ListAsync(query => query
            .Where(item => item.LegalOwnerId == owner)
            .Where(item => filter == StockPostingStatuses.Open
                ? item.Status == StockPostingStatus.Pending || item.Status == StockPostingStatus.Failed
                : filter == StockPostingStatuses.Pending ? item.Status == StockPostingStatus.Pending
                : filter == StockPostingStatuses.Failed ? item.Status == StockPostingStatus.Failed
                : filter == StockPostingStatuses.Posted ? item.Status == StockPostingStatus.Posted
                : item.Status == StockPostingStatus.Ignored)
            .OrderBy(item => item.RecordedAt).ThenBy(item => item.Id)
            .Skip(request.Page * PageSize)
            .Take(PageSize + 1), ct).ConfigureAwait(false);
        var items = rows.Take(PageSize).Select(item => new StockPostingResponse(item.Id, item.LegalOwnerId, item.SourceKind, item.Reference,
            item.ReasonCode, item.TransactionDate, item.RecordedAt, item.Status.ToString(), item.StatusReason, item.Attempts,
            item.LastAttemptAt, item.Value, item.JournalId,
            item.Lines.OrderBy(line => line.LineNumber).Select(line => new StockPostingLineResponse(line.BranchId, line.ProductId, line.Product,
                line.BaseUnit, line.Delta, line.UnitCost, line.ReasonCode, line.SuppliedUnitCost, line.SuppliedBy)).ToArray())).ToArray();
        return AppResponses.Success(new LedgerPage<StockPostingResponse>(items, rows.Count > PageSize));
    }

    public async Task<AppResponse<StockValuationResponse>> Handle(GetStockValuationQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<StockValuationResponse>("Set of books not found.");
        }

        var owner = book.LegalOwnerId;
        var branchId = request.BranchId;

        if (branchId.HasValue && !(await directory.ListBranchesAsync(owner, ct).ConfigureAwait(false)).Any(branch => branch.Id == branchId))
        {
            return AppResponses.Failure<StockValuationResponse>("Choose a branch of this legal owner.");
        }

        var valuations = await unit.ProductValuations.ListAsync(query => query.Where(row => row.LegalOwnerId == owner), ct).ConfigureAwait(false);
        var lots = await unit.TransitLots.ListAsync(query => query.Where(row => row.LegalOwnerId == owner && row.Quantity > 0), ct)
            .ConfigureAwait(false);
        var transit = lots.GroupBy(lot => lot.ProductId)
            .ToDictionary(group => group.Key, group => (Quantity: group.Sum(lot => lot.Quantity), Value: group.Sum(lot => lot.Value)));
        var roles = new[] { PostingRoles.Inventory, PostingRoles.InventoryInTransit };
        var accounts = await unit.PostingRoles.ListAsync(query => query.Where(mapping => mapping.BookId == book.Id && roles.Contains(mapping.Role))
            .Select(mapping => new { mapping.Role, mapping.AccountId }), ct).ConfigureAwait(false);
        var controlAccounts = accounts.Where(mapping => branchId == null || mapping.Role == PostingRoles.Inventory)
            .Select(mapping => mapping.AccountId).Distinct().ToArray();
        var journals = unit.Journals.FindAll();
        var control = (await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => new { line, journal })
            .Where(item => item.journal.BookId == book.Id && item.journal.Status == JournalStatus.Posted
                && controlAccounts.Contains(item.line.AccountId) && (branchId == null || item.line.BranchId == branchId))
            .GroupBy(item => 1)
            .Select(group => group.Sum(item => item.line.Debit - item.line.Credit)), ct).ConfigureAwait(false)).SingleOrDefault();
        var consumption = await unit.StockPostings.ListAsync(query => query
            .Where(item => item.LegalOwnerId == owner && item.SourceKind == StockOccurrenceKinds.OfflineConsumption
                && item.Status == StockPostingStatus.Ignored
                && (branchId == null || item.Lines.Any(line => line.BranchId == branchId)))
            .Select(item => item.Value ?? 0m), ct).ConfigureAwait(false);
        var awaiting = consumption.Sum();
        var open = await unit.StockPostings.CountAsync(item => item.LegalOwnerId == owner
            && (item.Status == StockPostingStatus.Pending || item.Status == StockPostingStatus.Failed), ct).ConfigureAwait(false);
        StockValuationRow[] rows;

        if (branchId is null)
        {
            rows = valuations.Where(row => row.Quantity > 0 || transit.ContainsKey(row.ProductId))
                .OrderBy(row => row.Product, StringComparer.OrdinalIgnoreCase)
                .Select(row =>
                {
                    var moving = transit.GetValueOrDefault(row.ProductId);
                    return new StockValuationRow(row.ProductId, row.Product, row.BaseUnit, row.Quantity - moving.Quantity, moving.Quantity,
                        row.AverageCost, row.Value - moving.Value);
                }).ToArray();
            var inTransit = transit.Values.Sum(item => item.Value);
            var subledger = valuations.Sum(row => row.Value);
            return AppResponses.Success(new StockValuationResponse(book.Id, null, rows, subledger - inTransit, inTransit, subledger, awaiting,
                control, control - subledger - awaiting, open));
        }

        var quantities = await BranchQuantitiesAsync(owner, branchId, ct).ConfigureAwait(false);
        var averages = valuations.ToDictionary(row => row.ProductId);
        rows = quantities.Where(pair => pair.Value != 0)
            .Select(pair =>
            {
                var valuation = averages.GetValueOrDefault(pair.Key.Product);
                var value = decimal.Round(pair.Value * (valuation?.AverageCost ?? 0m), 2, MidpointRounding.AwayFromZero);
                return new StockValuationRow(pair.Key.Product, valuation?.Product ?? pair.Key.Product.ToString("D"), valuation?.BaseUnit ?? "",
                    pair.Value, 0, valuation?.AverageCost, value);
            })
            .OrderBy(row => row.Product, StringComparer.OrdinalIgnoreCase).ToArray();
        var branchValue = rows.Sum(row => row.Value);
        return AppResponses.Success(new StockValuationResponse(book.Id, branchId, rows, branchValue, 0m, branchValue, awaiting,
            control, control - branchValue - awaiting, open));
    }

    /// <summary>
    /// Quantity held per branch and product, from every occurrence already valued. Stock lost in transit never reached its
    /// receiving branch, so its line does not count there.
    /// </summary>
    private async Task<Dictionary<(Guid Branch, Guid Product), long>> BranchQuantitiesAsync(Guid owner, Guid? branchId, CancellationToken ct)
    {
        var items = unit.StockPostings.FindAll().Where(item => item.LegalOwnerId == owner && item.ValuationApplied
            && item.SourceKind != StockOccurrenceKinds.TransferLoss);
        var sums = await unit.StockPostingLines.ListAsync(query => query
            .Join(items, line => line.ItemId, item => item.Id, (line, item) => line)
            .Where(line => branchId == null || line.BranchId == branchId)
            .GroupBy(line => new { line.BranchId, line.ProductId })
            .Select(group => new { group.Key.BranchId, group.Key.ProductId, Quantity = group.Sum(line => line.Delta) }), ct).ConfigureAwait(false);
        return sums.ToDictionary(row => (row.BranchId, row.ProductId), row => row.Quantity);
    }
}
