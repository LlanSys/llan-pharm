using System.Text.Json;
using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(CreateStockDocumentCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
    {
        var r = command.Request;
        var canonical = Canonical(r);
        var prior = await unit.StockDocuments.FirstOrDefaultAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false);

        if (prior is not null)
        {
            return prior.Canonical == canonical ? AppResponses.Success(prior.Id) : Fail("That operation identifier belongs to different document content.");
        }

        if (await unit.InventoryEvents.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await unit.StockTransfers.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await AuthorityOperationTakenAsync(r.OperationId, ct).ConfigureAwait(false))
        {
            return Fail("That operation identifier is already in use.");
        }

        var location = await ActiveLocationAsync(r.LocationId, ct).ConfigureAwait(false);

        if (location is null)
        {
            return Fail("Select an active, legally owned location in this chain.");
        }

        if (r.Kind == "Adjustment" && await unit.Stocktakes.AnyAsync(
            x => x.LocationId == location.Id && x.ReviewedAt == null, ct).ConfigureAwait(false))
        {
            return Fail("Review the location's open stocktake before preparing a standalone adjustment.");
        }

        if (await unit.StockDocuments.AnyAsync(item => !item.CancelledAt.HasValue && item.LegalOwnerId == location.LegalOwnerId && item.Kind == r.Kind && item.Reference == r.Reference.Trim().ToUpperInvariant(), ct).ConfigureAwait(false))
        {
            return Fail("This source reference was already submitted for the legal owner and document kind.");
        }

        var ids = r.Lines.Select(item => item.BatchId).ToArray();

        if (ids.Distinct().Count() != ids.Length)
        {
            return Fail("Duplicate batch rows must be reconciled before submitting this import.");
        }

        var batches = await unit.StockBatches.ListAsync(query => query.Where(item => ids.Contains(item.Id) && item.LegalOwnerId == location.LegalOwnerId), ct).ConfigureAwait(false);

        if (batches.Count != ids.Length)
        {
            return Fail("One or more batches do not belong to this legal owner and chain.");
        }

        var productIds = batches.Select(item => item.ProductId).Distinct().ToArray();
        var products = (await unit.CatalogProducts.ListAsync(query => query.Where(item => productIds.Contains(item.Id) && item.ApprovedAt.HasValue), ct).ConfigureAwait(false)).ToDictionary(item => item.Id);

        if (products.Count != productIds.Length)
        {
            return Fail("Every batch must identify an approved catalog product.");
        }

        var packIds = r.Lines.Where(item => item.PackId.HasValue).Select(item => item.PackId!.Value).Distinct().ToArray();
        var packs = (await unit.ProductPacks.ListAsync(query => query.Where(item => packIds.Contains(item.Id) && item.EndedAt == null), ct).ConfigureAwait(false)).ToDictionary(item => item.Id);
        var (positions, consistent) = await PositionsAsync([location.Id], ids, ct).ConfigureAwait(false);

        if (!consistent)
        {
            return Fail("The stock projection does not reconcile with its ledger. Resolve the discrepancy before continuing.");
        }

        var row = new StockDocument(r.OperationId, location.LegalOwnerId, location.Id, r.Kind, r.Reference, r.Reason, canonical, Actor, r.ReasonCode)
        {
            TenantId = tenant.TenantId
        };

        foreach (var line in r.Lines)
        {
            var batch = batches.Single(item => item.Id == line.BatchId);
            var product = products[batch.ProductId];
            var quantity = line.Quantity;
            long factor = 1;

            if (line.PackId.HasValue)
            {
                if (!packs.TryGetValue(line.PackId.Value, out var pack) || pack.ProductId != product.Id || pack.BaseUnit != product.BaseUnit)
                {
                    return Fail("Select a current pack for the exact product and stock unit.");
                }

                factor = pack.UnitsPerPack;

                if (quantity > 0 && !pack.TryConvert(quantity, out quantity))
                {
                    return Fail("Pack conversion exceeds the supported quantity.");
                }
            }

            var current = positions.GetValueOrDefault((location.Id, line.BatchId))?.Quantity ?? 0;

            if (r.Kind != "Adjustment" && quantity <= 0)
            {
                return Fail("Opening stock and receipts require positive quantities.");
            }

            if (r.Kind == "Opening" && current != 0)
            {
                return Fail("Opening stock requires an empty batch position; use a reviewed receipt or count adjustment instead.");
            }

            var delta = r.Kind == "Adjustment" ? quantity - current : quantity;

            if (delta == 0)
            {
                return Fail("A count without a variance needs no stock adjustment.");
            }

            if ((delta > 0 && StockAdjustmentReasonCodes.OnlyDecreases(r.ReasonCode))
                || (delta < 0 && StockAdjustmentReasonCodes.OnlyIncreases(r.ReasonCode)))
            {
                return Fail($"A {StockAdjustmentReasonCodes.Label(r.ReasonCode!).ToLowerInvariant()} adjustment cannot move stock the other way. Split it into separate adjustments.");
            }

            row.Lines.Add(new StockDocumentLine(row.Id, batch.Id, delta, r.Kind is "Opening" or "Adjustment" ? current : null, line.Quantity, factor, line.BaseUnitCost, product.Sku + " | " + product.Name, product.BaseUnit, Actor, line.PackId) { TenantId = tenant.TenantId });
        }

        await unit.StockDocuments.CreateAsync(row, ct).ConfigureAwait(false);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }, ct);
    }

    private static Guid[] CapturedPackIds(StockDocument document)
    {
        var packIds = document.Lines.Select(x => x.PackId).OfType<Guid>().ToHashSet();

        if (document.Lines.Any(x => x.PackId is null))
        {
            // Older drafts stored pack identity only in the canonical input. Imports have Rows instead of Lines.
            using var snapshot = JsonDocument.Parse(document.Canonical);

            if (snapshot.RootElement.TryGetProperty(nameof(CreateStockDocumentRequest.Lines), out var lines)
                && lines.ValueKind == JsonValueKind.Array)
            {
                foreach (var line in lines.EnumerateArray())
                {
                    if (line.TryGetProperty(nameof(StockInputLine.PackId), out var pack)
                        && pack.ValueKind == JsonValueKind.String && pack.TryGetGuid(out var id))
                    {
                        packIds.Add(id);
                    }
                }
            }
        }

        return packIds.ToArray();
    }

    public Task<AppResponse<Guid>> Handle(PostStockDocumentCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var row = await unit.StockDocuments.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null)
            {
                return Fail("The stock document is unavailable.");
            }

            if (row.PostedAt.HasValue)
            {
                return row.ApprovalEvidence == command.Request.Evidence.Trim() ? AppResponses.Success(row.Id) : Fail("Posted approval evidence cannot be replaced.");
            }

            if (!row.CanPost(Actor, command.Request.Evidence))
            {
                return Fail("A different authorized approver must review this document before posting.");
            }

            var location = await ActiveLocationAsync(row.LocationId, ct).ConfigureAwait(false);

            if (location is null || location.LegalOwnerId != row.LegalOwnerId)
            {
                return Fail("The document's branch or legal ownership is unavailable.");
            }

            var packIds = CapturedPackIds(row);

            if (packIds.Length > 0)
            {
                var currentPacks = await unit.ProductPacks.ListAsync(q => q.Where(x => packIds.Contains(x.Id)
                    && x.EndedAt == null).Select(x => x.Id), ct).ConfigureAwait(false);

                if (currentPacks.Count != packIds.Length)
                {
                    return Fail("A pack changed after this draft was captured. Reject the draft and prepare a new document with the current pack.");
                }
            }

            var ids = row.Lines.Select(item => item.BatchId).ToArray();
            var batches = await unit.StockBatches.ListAsync(query => query.Where(item => ids.Contains(item.Id) && item.LegalOwnerId == row.LegalOwnerId), ct).ConfigureAwait(false);

            if (batches.Count != ids.Length)
            {
                return Fail("A batch is unavailable or belongs to another legal owner.");
            }

            var (positions, consistent) = await PositionsAsync([location.Id], ids, ct).ConfigureAwait(false);

            if (!consistent)
            {
                return Fail("Stock and ledger do not reconcile. Posting is blocked.");
            }

            if (row.Kind == "Adjustment" && await unit.Stocktakes.AnyAsync(
                x => x.LocationId == location.Id && x.ReviewedAt == null, ct).ConfigureAwait(false))
            {
                return Fail("Review the location's open stocktake before posting a standalone adjustment.");
            }

            if (row.Kind == "Adjustment" && await unit.StockAllocations.AnyAsync(
                x => x.LocationId == location.Id && ids.Contains(x.BatchId) && !x.Window.BudgetReturnId.HasValue && !x.Window.SettlementId.HasValue, ct).ConfigureAwait(false))
            {
                return Fail("Settle outstanding till allocations before posting a count adjustment.");
            }
            var now = Now;
            var date = await BusinessDateAsync(location, now, ct).ConfigureAwait(false);
            var incoming = batches.Where(batch => row.Lines.Any(line => line.BatchId == batch.Id && line.Delta > 0)).ToArray();

            if (location.Kind == "Available" && !await ProductsApprovedAsync(incoming, ct).ConfigureAwait(false))
            {
                return Fail("An incoming product is retired or not approved. Review the source and quarantine physical custody.");
            }

            foreach (var line in row.Lines)
            {
                var position = positions.GetValueOrDefault((location.Id, line.BatchId));

                if (line.ExpectedQuantity.HasValue && (position?.Quantity ?? 0) != line.ExpectedQuantity.Value)
                {
                    return Fail("Stock moved after this count/import preview. Reject it and submit a fresh reviewed document.");
                }

                if (!(position ?? new StockBalance(location.Id, line.BatchId, Actor)).CanApply(line.Delta))
                {
                    return Fail("This posting would create negative stock or overflow.");
                }

                if (location.Kind == "Available" && line.Delta > 0 && !batches.Single(item => item.Id == line.BatchId).IsEligible(date))
                {
                    return Fail("Blocked or expiring stock can only be received into quarantine.");
                }
            }

            await unit.InventoryEvents.CreateAsync(new InventoryEvent(row.Id, "DocumentPosted", row.Id, row.Canonical, Actor, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);

            foreach (var line in row.Lines)
            {
                await ApplyAsync(positions, location.Id, line.BatchId, line.Delta, ct).ConfigureAwait(false);
                await unit.StockMovements.CreateAsync(new StockMovement(row.Id, row.LegalOwnerId, location.Id, line.BatchId, line.Delta, line.ProductSnapshot, line.BaseUnit, row.Kind == "Adjustment" ? null : line.BaseUnitCost, Actor, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            }

            row.MarkPosted(Actor, command.Request.Evidence, now);
            await unit.StockDocuments.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }
}
