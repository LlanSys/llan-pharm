using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Persistence.Features.Operations.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.Operations.Directory;

/// <summary>Projects committed inventory events and their stock movements into ledger occurrences. Read-only.</summary>
internal sealed class StockLedgerFeed(OperationsDBContext db) : IStockLedgerFeed
{
    private const string DocumentPosted = "DocumentPosted";
    private const string StocktakeReviewed = "StocktakeReviewed";
    private const string TransferIssued = "TransferIssued";
    private const string TransferReceived = "TransferReceived";
    private const string ShortageReviewed = "TransferShortageReviewed";
    private const string Consumed = "OfflineInventoryConsumed";

    private static readonly string[] EventKinds =
        [DocumentPosted, StocktakeReviewed, TransferIssued, TransferReceived, ShortageReviewed, Consumed];

    public async Task<StockFeedPage> ReadAsync(DateTimeOffset after, DateTimeOffset until, int take, CancellationToken ct)
    {
        var size = Math.Clamp(take, 1, 500);
        var window = db.InventoryEvents.AsNoTracking()
            .Where(item => EventKinds.Contains(item.Kind) && item.CreatedAt > after && item.CreatedAt <= until)
            .Select(item => new { item.Id, item.Kind, item.SourceId, item.Reference, item.OccurredAt, item.CreatedAt });
        var events = await window.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id).Take(size + 1)
            .ToListAsync(ct).ConfigureAwait(false);
        var hasMore = events.Count > size;

        if (hasMore)
        {
            // The next read starts strictly after the last timestamp returned, so a page never splits one timestamp.
            var cut = events[size].CreatedAt;
            events = events.Where(item => item.CreatedAt < cut).ToList();

            if (events.Count == 0)
            {
                events = await window.Where(item => item.CreatedAt == cut).OrderBy(item => item.Id)
                    .ToListAsync(ct).ConfigureAwait(false);
            }
        }

        if (events.Count == 0)
        {
            return new StockFeedPage([], after, false);
        }

        var scannedThrough = events[^1].CreatedAt;
        var ids = events.Select(item => item.Id).ToArray();
        var sources = events.Select(item => item.SourceId).Distinct().ToArray();

        var movements = await (
            from movement in db.StockMovements.AsNoTracking()
            join location in db.StockLocations.AsNoTracking() on movement.LocationId equals location.Id
            join batch in db.StockBatches.AsNoTracking() on movement.BatchId equals batch.Id
            join product in db.CatalogProducts.AsNoTracking() on batch.ProductId equals product.Id
            where ids.Contains(movement.OperationId)
            select new
            {
                movement.OperationId, movement.LegalOwnerId, location.BranchId, movement.BatchId, batch.ProductId,
                Product = product.Sku + " | " + product.Name, product.BaseUnit, movement.Delta, movement.BaseUnitCost
            }).ToListAsync(ct).ConfigureAwait(false);
        var documents = await db.StockDocuments.AsNoTracking().Where(item => sources.Contains(item.Id))
            .Select(item => new { item.Id, item.Kind, item.Reference, item.ReasonCode, item.LegalOwnerId })
            .ToDictionaryAsync(item => item.Id, ct).ConfigureAwait(false);
        var stocktakes = await db.Stocktakes.AsNoTracking().Where(item => sources.Contains(item.Id))
            .Select(item => new { item.Id, item.Reference })
            .ToDictionaryAsync(item => item.Id, ct).ConfigureAwait(false);
        var stocktakeReasons = await db.StocktakeLines.AsNoTracking().Where(item => sources.Contains(item.StocktakeId))
            .Select(item => new { item.StocktakeId, item.BatchId, item.Reason })
            .ToListAsync(ct).ConfigureAwait(false);
        var shortages = await (
            from report in db.TransferDiscrepancies.AsNoTracking()
            join line in db.Set<StockTransferLine>().AsNoTracking()
                on report.TransferLineId equals line.Id
            where sources.Contains(report.Id)
            select new { report.Id, report.Quantity, report.ConfirmedLoss, line.TransferId, line.BatchId })
            .ToDictionaryAsync(item => item.Id, ct).ConfigureAwait(false);
        var transferIds = sources.Concat(shortages.Values.Select(item => item.TransferId)).Distinct().ToArray();
        var transfers = await (
            from transfer in db.StockTransfers.AsNoTracking()
            join source in db.StockLocations.AsNoTracking() on transfer.SourceId equals source.Id
            join destination in db.StockLocations.AsNoTracking() on transfer.DestinationId equals destination.Id
            where transferIds.Contains(transfer.Id)
            select new { transfer.Id, transfer.Reference, transfer.LegalOwnerId, From = source.BranchId, To = destination.BranchId })
            .ToDictionaryAsync(item => item.Id, ct).ConfigureAwait(false);
        var shortageBatches = shortages.Values.Select(item => item.BatchId).Distinct().ToArray();
        var shortageProducts = await (
            from batch in db.StockBatches.AsNoTracking()
            join product in db.CatalogProducts.AsNoTracking() on batch.ProductId equals product.Id
            where shortageBatches.Contains(batch.Id)
            select new { batch.Id, batch.ProductId, Product = product.Sku + " | " + product.Name, product.BaseUnit })
            .ToDictionaryAsync(item => item.Id, ct).ConfigureAwait(false);
        var zones = await db.Branches.AsNoTracking().Select(item => new { item.Id, item.TimeZoneId })
            .ToDictionaryAsync(item => item.Id, item => item.TimeZoneId, ct).ConfigureAwait(false);

        DateOnly DateAt(Guid branchId, DateTimeOffset instant)
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(zones.GetValueOrDefault(branchId) ?? "Africa/Nairobi");
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
        }

        var occurrences = new List<StockOccurrence>();

        foreach (var item in events)
        {
            var moved = movements.Where(row => row.OperationId == item.Id).ToArray();

            if (item.Kind == ShortageReviewed)
            {
                if (shortages.TryGetValue(item.SourceId, out var shortage) && shortage.ConfirmedLoss == true
                    && transfers.TryGetValue(shortage.TransferId, out var lostFrom) && shortageProducts.TryGetValue(shortage.BatchId, out var lost))
                {
                    occurrences.Add(new StockOccurrence(item.Id, StockOccurrenceKinds.TransferLoss, lostFrom.LegalOwnerId, item.CreatedAt,
                        DateAt(lostFrom.To, item.OccurredAt), lostFrom.Reference, null, lostFrom.Id, lostFrom.From, lostFrom.To,
                        [new StockOccurrenceLine(lostFrom.To, lost.ProductId, lost.Product, lost.BaseUnit, -shortage.Quantity, null, null)]));
                }

                continue;
            }

            if (moved.Length == 0)
            {
                // A rejected stocktake review, for example: recorded work with no stock effect.
                continue;
            }

            var owner = moved[0].LegalOwnerId;
            var date = DateAt(moved[0].BranchId, item.OccurredAt);
            string kind;
            var reference = item.Reference ?? "";
            string? reasonCode = null;
            Guid? transferId = null, from = null, to = null;
            Dictionary<Guid, string?>? lineReasons = null;

            switch (item.Kind)
            {
                case DocumentPosted when documents.TryGetValue(item.SourceId, out var document):
                    kind = document.Kind switch
                    {
                        "Opening" => StockOccurrenceKinds.OpeningStock,
                        "Receipt" => StockOccurrenceKinds.StockReceipt,
                        _ => StockOccurrenceKinds.StockAdjustment
                    };
                    reference = document.Reference;
                    reasonCode = document.ReasonCode;
                    break;
                case StocktakeReviewed:
                    kind = StockOccurrenceKinds.StocktakeVariance;
                    reference = stocktakes.GetValueOrDefault(item.SourceId)?.Reference ?? reference;
                    lineReasons = stocktakeReasons.Where(row => row.StocktakeId == item.SourceId)
                        .ToDictionary(row => row.BatchId, row => row.Reason);
                    break;
                case TransferIssued or TransferReceived when transfers.TryGetValue(item.SourceId, out var transfer):
                    kind = item.Kind == TransferIssued ? StockOccurrenceKinds.TransferIssued : StockOccurrenceKinds.TransferReceived;
                    reference = transfer.Reference;
                    (transferId, from, to) = (transfer.Id, transfer.From, transfer.To);
                    break;
                case Consumed:
                    kind = StockOccurrenceKinds.OfflineConsumption;
                    break;
                default:
                    continue;
            }

            var lines = moved.Select(row => new StockOccurrenceLine(row.BranchId, row.ProductId, row.Product, row.BaseUnit, row.Delta,
                kind is StockOccurrenceKinds.OpeningStock or StockOccurrenceKinds.StockReceipt ? row.BaseUnitCost : null,
                lineReasons?.GetValueOrDefault(row.BatchId))).ToArray();
            occurrences.Add(new StockOccurrence(item.Id, kind, owner, item.CreatedAt, date, reference, reasonCode, transferId, from, to, lines));
        }

        return new StockFeedPage(occurrences, scannedThrough, hasMore);
    }
}
