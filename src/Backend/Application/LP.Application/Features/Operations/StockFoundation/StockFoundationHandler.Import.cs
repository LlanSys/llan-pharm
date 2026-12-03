using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(PreviewOpeningImportCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
    {
        var r = command.Request;
        var canonical = Canonical(r);
        var prior = await unit.StockDocuments.FirstOrDefaultAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false);

        if (prior is not null)
        {
            return prior.Canonical == canonical ? AppResponses.Success(prior.Id) : Fail("That import identifier already has different content.");
        }

        if (await unit.InventoryEvents.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await unit.StockTransfers.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await AuthorityOperationTakenAsync(r.OperationId, ct).ConfigureAwait(false))
        {
            return Fail("That import identifier is already in use.");
        }

        var location = await ActiveLocationAsync(r.LocationId, ct).ConfigureAwait(false);

        if (location is null)
        {
            return Fail("Choose an active owned stock location.");
        }

        if (await unit.StockDocuments.AnyAsync(item => item.LegalOwnerId == location.LegalOwnerId && item.Kind == "Opening" && !item.CancelledAt.HasValue && item.Reference == r.Reference.Trim().ToUpperInvariant(), ct).ConfigureAwait(false))
        {
            return Fail("This opening reference already has a reviewed draft or posting.");
        }

        var skus = r.Rows.Select(item => item.Sku.Trim().ToUpperInvariant()).Distinct().ToArray();
        var products = (await unit.CatalogProducts.ListAsync(query => query.Where(item => skus.Contains(item.Sku) && item.ApprovedAt.HasValue && item.RetiredAt == null), ct).ConfigureAwait(false)).ToDictionary(item => item.Sku);
        var productIds = products.Values.Select(item => item.Id).ToArray();
        var batches = await unit.StockBatches.ListAsync(query => query.Where(item => productIds.Contains(item.ProductId) && item.LegalOwnerId == location.LegalOwnerId), ct).ConfigureAwait(false);
        var known = batches.ToDictionary(item => (item.ProductId, item.Lot));
        var errors = new Dictionary<string, List<string>>();
        var seen = new HashSet<(string, string)>();

        for (var index = 0; index < r.Rows.Count; index++)
        {
            var line = r.Rows[index];
            var sku = line.Sku.Trim().ToUpperInvariant();
            var lot = line.Lot.Trim().ToUpperInvariant();
            var issues = new List<string>();

            if (!seen.Add((sku, lot)))
            {
                issues.Add("Duplicate product/lot row: reconcile its quantity before import.");
            }

            if (!products.TryGetValue(sku, out var product))
            {
                issues.Add("The SKU is missing or not approved in this chain.");
            }
            else if (known.TryGetValue((product.Id, lot), out var batch) && batch.ExpiryDate != line.ExpiryDate)
            {
                issues.Add("Expiry conflicts with the existing product/lot identity.");
            }

            if (issues.Count > 0)
            {
                errors.Add($"Rows[{index}]", issues);
            }
        }

        if (errors.Count > 0)
        {
            return AppResponses.ValidationFailure<Guid>(errors);
        }

        var ids = batches.Select(item => item.Id).ToArray();
        var (positions, consistent) = await PositionsAsync([location.Id], ids, ct).ConfigureAwait(false);

        if (!consistent)
        {
            return Fail("Stock and ledger do not reconcile. Import is blocked.");
        }

        var row = new StockDocument(r.OperationId, location.LegalOwnerId, location.Id, "Opening", r.Reference, r.Reason, canonical, Actor)
        {
            TenantId = tenant.TenantId
        };

        var newBatches = new List<StockBatch>();

        foreach (var line in r.Rows)
        {
            var product = products[line.Sku.Trim().ToUpperInvariant()];
            var lot = line.Lot.Trim().ToUpperInvariant();

            if (!known.TryGetValue((product.Id, lot), out var batch))
            {
                batch = new StockBatch(location.LegalOwnerId, product.Id, lot, line.ExpiryDate, Actor)
                {
                    TenantId = tenant.TenantId
                };

                newBatches.Add(batch);
            }

            if ((positions.GetValueOrDefault((location.Id, batch.Id))?.Quantity ?? 0) != 0)
            {
                return Fail("An imported batch already has stock at this location. Use a receipt or count adjustment.");
            }

            row.Lines.Add(new StockDocumentLine(row.Id, batch.Id, line.BaseQuantity, 0, line.BaseQuantity, 1, line.BaseUnitCost, product.Sku + " | " + product.Name, product.BaseUnit, Actor) { TenantId = tenant.TenantId });
        }

        // All rows have passed before any entity is staged for persistence.
        foreach (var batch in newBatches)
        {
            await unit.StockBatches.CreateAsync(batch, ct).ConfigureAwait(false);
        }

        await unit.StockDocuments.CreateAsync(row, ct).ConfigureAwait(false);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }, ct);
    }
}
