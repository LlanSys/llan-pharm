using LP.Domain.Features.Operations.StockFoundation.Contracts;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.Operations.StockFoundation.Repositories;

internal sealed partial class StockLedgerReader
{
    public async Task<StockReorderPosition> ReadReorderPositionAsync(Guid locationId, Guid ownerId, Guid productId,
        DateOnly businessDate, bool allowsUndated, CancellationToken ct)
    {
        var batches = await db.StockBatches.Where(x => x.ProductId == productId && x.LegalOwnerId == ownerId)
            .Select(x => new { x.Id, x.IsBlocked, x.ExpiryDate }).ToListAsync(ct).ConfigureAwait(false);

        var batchIds = batches.Select(x => x.Id).ToArray();
        var eligible = batches.Where(x => !x.IsBlocked
            && (x.ExpiryDate > businessDate || (x.ExpiryDate == null && allowsUndated)))
            .Select(x => x.Id).ToHashSet();

        var balances = await db.StockBalances.Where(x => x.LocationId == locationId && batchIds.Contains(x.BatchId))
            .Select(x => new { x.BatchId, x.Quantity }).ToListAsync(ct).ConfigureAwait(false);

        var movements = await db.StockMovements.Where(x => x.LocationId == locationId && batchIds.Contains(x.BatchId))
            .GroupBy(x => x.BatchId).Select(group => new { BatchId = group.Key, Quantity = group.Sum(x => x.Delta) })
            .ToListAsync(ct).ConfigureAwait(false);

        var reservations = await db.StockAllocations.Where(x => x.LocationId == locationId && batchIds.Contains(x.BatchId)
            && x.Window.SettlementId == null && x.Window.BudgetReturnId == null)
            .GroupBy(x => x.BatchId).Select(group => new
            {
                BatchId = group.Key,
                Quantity = group.Sum(x => x.Quantity - x.ConsumedQuantity)
            }).ToListAsync(ct).ConfigureAwait(false);

        var balanceByBatch = balances.ToDictionary(x => x.BatchId, x => x.Quantity);
        var movementByBatch = movements.ToDictionary(x => x.BatchId, x => x.Quantity);
        var reservedByBatch = reservations.ToDictionary(x => x.BatchId, x => x.Quantity);
        var keys = batchIds.Concat(balanceByBatch.Keys).Concat(movementByBatch.Keys).Concat(reservedByBatch.Keys).Distinct();
        decimal eligibleOnHand = 0;
        decimal reserved = 0;
        decimal available = 0;
        var consistent = true;

        foreach (var batchId in keys)
        {
            var onHand = balanceByBatch.GetValueOrDefault(batchId);
            var ledger = movementByBatch.GetValueOrDefault(batchId);
            var held = reservedByBatch.GetValueOrDefault(batchId);
            consistent &= onHand == ledger && held <= onHand;
            reserved += held;

            if (eligible.Contains(batchId))
            {
                eligibleOnHand += onHand;
                available += Math.Max(0, onHand - held);
            }
        }

        var arrivals = await db.StockTransfers.Where(x => x.DestinationId == locationId && x.LegalOwnerId == ownerId
            && x.CancelledAt == null).SelectMany(transfer => transfer.Lines.Where(line => batchIds.Contains(line.BatchId))
                .Select(line => new { transfer.IssuedAt, line.BatchId, line.Quantity, line.Dispatched, line.Received, line.Lost, line.Disputed }))
            .ToListAsync(ct).ConfigureAwait(false);

        decimal eligibleInbound = 0;
        decimal unresolvedInbound = 0;
        decimal plannedInbound = 0;

        foreach (var arrival in arrivals)
        {
            if (!arrival.IssuedAt.HasValue)
            {
                plannedInbound += arrival.Quantity;
                continue;
            }

            var transit = (arrival.Dispatched ?? arrival.Quantity) - arrival.Received - arrival.Lost;

            if (eligible.Contains(arrival.BatchId))
            {
                eligibleInbound += transit - arrival.Disputed;
            }

            unresolvedInbound += transit - (eligible.Contains(arrival.BatchId) ? transit - arrival.Disputed : 0);
        }

        var receipts = await db.StockDocuments.Where(x => x.LocationId == locationId && x.LegalOwnerId == ownerId
            && x.Kind == "Receipt" && x.PostedAt == null && x.CancelledAt == null)
            .SelectMany(document => document.Lines.Where(line => batchIds.Contains(line.BatchId)))
            .Select(line => (decimal)line.Delta).ToListAsync(ct).ConfigureAwait(false);

        return new StockReorderPosition(eligibleOnHand, reserved, available, eligibleInbound, unresolvedInbound,
            plannedInbound, receipts.Sum(), consistent);
    }
}
