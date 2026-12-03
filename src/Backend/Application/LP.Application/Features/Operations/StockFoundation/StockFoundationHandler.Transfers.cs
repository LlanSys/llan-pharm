using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(CreateStockTransferCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
    {
        var r = command.Request;
        var canonical = Canonical(r);
        var prior = await unit.StockTransfers.FirstOrDefaultAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false);

        if (prior is not null)
        {
            return prior.Canonical == canonical ? AppResponses.Success(prior.Id) : Fail("That transfer operation has different content.");
        }

        if (await unit.StockDocuments.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await unit.InventoryEvents.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await AuthorityOperationTakenAsync(r.OperationId, ct).ConfigureAwait(false))
        {
            return Fail("That operation identifier is already in use.");
        }

        var source = await ActiveLocationAsync(r.SourceId, ct).ConfigureAwait(false);
        var destination = await ActiveLocationAsync(r.DestinationId, ct).ConfigureAwait(false);

        if (source is null || destination is null || source.Id == destination.Id || source.LegalOwnerId != destination.LegalOwnerId)
        {
            return Fail("Choose distinct active locations owned by the same legal entity. Cross-owner transfers need a separate accounting workflow.");
        }

        if (await unit.StockTransfers.AnyAsync(item => !item.CancelledAt.HasValue && item.LegalOwnerId == source.LegalOwnerId && item.Reference == r.Reference.Trim().ToUpperInvariant(), ct).ConfigureAwait(false))
        {
            return Fail("That transfer reference already exists.");
        }

        var ids = r.Lines.Select(item => item.BatchId).ToArray();

        if (ids.Distinct().Count() != ids.Length)
        {
            return Fail("List each batch once in a transfer.");
        }

        var batches = await unit.StockBatches.ListAsync(query => query.Where(item => ids.Contains(item.Id) && item.LegalOwnerId == source.LegalOwnerId), ct).ConfigureAwait(false);

        if (batches.Count != ids.Length)
        {
            return Fail("A transfer batch has different ownership or is unavailable.");
        }

        var productIds = batches.Select(item => item.ProductId).Distinct().ToArray();
        var products = (await unit.CatalogProducts.ListAsync(query => query.Where(item => productIds.Contains(item.Id)), ct).ConfigureAwait(false)).ToDictionary(item => item.Id);

        if (products.Count != productIds.Length || products.Values.Any(item => !item.ApprovedAt.HasValue))
        {
            return Fail("A transfer product is retired or not approved. Review the catalog before preparing stock custody.");
        }

        var row = new StockTransfer(r.OperationId, source.LegalOwnerId, source.Id, destination.Id, r.Reference, canonical, Actor)
        {
            TenantId = tenant.TenantId
        };

        foreach (var line in r.Lines)
        {
            var product = products[batches.Single(item => item.Id == line.BatchId).ProductId];
            row.Lines.Add(new StockTransferLine(row.Id, line.BatchId, line.Quantity, product.Sku + " | " + product.Name, product.BaseUnit, Actor) { TenantId = tenant.TenantId });
        }

        await unit.StockTransfers.CreateAsync(row, ct).ConfigureAwait(false);
        return await SaveAsync(row.Id, ct).ConfigureAwait(false);
    }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ApproveStockTransferCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var row = await unit.StockTransfers.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.Approve(Actor, command.Request.Evidence, Now))
            {
                return Fail("A different authorized approver must approve this transfer.");
            }

            await unit.StockTransfers.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(IssueStockTransferCommand command, CancellationToken ct)
    {
        return DispatchAsync(command.Id, null, ct);
    }

    public Task<AppResponse<Guid>> Handle(DispatchStockTransferCommand command, CancellationToken ct)
    {
        return DispatchAsync(command.Id, command.Request, ct);
    }

    private Task<AppResponse<Guid>> DispatchAsync(Guid transferId, DispatchStockTransferRequest? request, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            const string kind = "TransferIssued";
            var canonical = request is null ? null : Canonical(request);

            if (request is not null)
            {
                var replay = await InventoryWorkReplayAsync(request.OperationId, kind, transferId, canonical!, ct)
                    .ConfigureAwait(false);

                if (replay is not null)
                {
                    return replay;
                }
            }

            var row = await unit.StockTransfers.FirstOrDefaultAsync(item => item.Id == transferId, ct).ConfigureAwait(false);

            if (row is null || row.CancelledAt.HasValue || !row.ApprovedAt.HasValue)
            {
                return Fail("Only an approved, active transfer can be issued.");
            }

            if (row.IssuedAt.HasValue)
            {
                return request is null ? AppResponses.Success(row.Id) : Fail("This transfer already has a dispatch.");
            }

            var planned = row.Lines.ToDictionary(x => x.BatchId);

            if (request is not null && (request.Lines.Select(x => x.BatchId).Distinct().Count() != request.Lines.Count
                || request.Lines.Any(x => !planned.TryGetValue(x.BatchId, out var line) || x.Quantity > line.Quantity)))
            {
                return Fail("Dispatch each batch once and stay within its approved quantity.");
            }

            var dispatched = request is null ? planned.ToDictionary(x => x.Key, x => x.Value.Quantity)
                : request.Lines.ToDictionary(x => x.BatchId, x => x.Quantity);

            var source = await ActiveLocationAsync(row.SourceId, ct).ConfigureAwait(false);
            var destination = await ActiveLocationAsync(row.DestinationId, ct).ConfigureAwait(false);

            if (source is null || destination is null || source.LegalOwnerId != row.LegalOwnerId || destination.LegalOwnerId != row.LegalOwnerId)
            {
                return Fail("Transfer ownership or branch access is unavailable.");
            }

            var ids = dispatched.Keys.ToArray();
            var batches = await unit.StockBatches.ListAsync(query => query.Where(item => ids.Contains(item.Id)
                && item.LegalOwnerId == row.LegalOwnerId), ct).ConfigureAwait(false);

            if (batches.Count != ids.Length)
            {
                return Fail("A batch is unavailable for this transfer.");
            }

            var (positions, consistent) = await PositionsAsync([source.Id], ids, ct).ConfigureAwait(false);

            if (!consistent)
            {
                return Fail("Stock and ledger do not reconcile. Transfer issue is blocked.");
            }

            var heldRows = await unit.StockAllocations.ListAsync(q => q.Where(x => x.LocationId == source.Id
                && ids.Contains(x.BatchId) && x.Window.BudgetReturnId == null && x.Window.SettlementId == null)
                .GroupBy(x => x.BatchId).Select(g => new { BatchId = g.Key, Quantity = g.Sum(x => x.Quantity - x.ConsumedQuantity) }),
                ct).ConfigureAwait(false);

            var held = heldRows.ToDictionary(x => x.BatchId, x => x.Quantity);

            if (dispatched.Any(pair => pair.Value > (positions.GetValueOrDefault((source.Id, pair.Key))?.Quantity ?? 0)
                - held.GetValueOrDefault(pair.Key)))
            {
                return Fail("Transfer quantity exceeds stock not reserved for offline tills.");
            }

            var now = Now;

            if (destination.Kind == "Available")
            {
                var date = await BusinessDateAsync(destination, now, ct).ConfigureAwait(false);

                if (batches.Any(x => !x.IsEligible(date)) || !await ProductsApprovedAsync(batches, ct).ConfigureAwait(false))
                {
                    return Fail("Restricted, expiring, or retired stock must move into quarantine.");
                }
            }

            var operationId = request?.OperationId ?? Guid.CreateVersion7();

            if (!row.Issue(operationId, now, dispatched))
            {
                return Fail("The dispatched quantities do not match the approved transfer scope.");
            }

            await RecordInventoryWorkAsync(operationId, kind, row.Id, canonical ?? row.Canonical, now, ct).ConfigureAwait(false);

            foreach (var (batchId, quantity) in dispatched)
            {
                var line = planned[batchId];
                await ApplyAsync(positions, source.Id, batchId, -quantity, ct).ConfigureAwait(false);
                await unit.StockMovements.CreateAsync(new StockMovement(operationId, row.LegalOwnerId, source.Id,
                    batchId, -quantity, line.ProductSnapshot, line.BaseUnit, null, Actor, now)
                {
                    TenantId = tenant.TenantId
                }, ct).ConfigureAwait(false);
            }

            await unit.StockTransfers.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ReceiveStockTransferCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var r = command.Request;
            var canonical = Canonical(r);
            var replay = await ReplayAsync(r.OperationId, "TransferReceived", command.Id, canonical, ct).ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            if (await unit.StockDocuments.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await unit.StockTransfers.AnyAsync(item => item.Id == r.OperationId, ct).ConfigureAwait(false) || await AuthorityOperationTakenAsync(r.OperationId, ct).ConfigureAwait(false))
            {
                return Fail("That operation identifier is already in use.");
            }

            var normalizedReference = r.Reference.Trim().ToUpperInvariant();

            if (await unit.InventoryEvents.AnyAsync(item => item.Kind == "TransferReceived" &&
                item.SourceId == command.Id && item.Reference == normalizedReference, ct).ConfigureAwait(false))
            {
                return Fail("This receipt reference was already recorded for the transfer. Refresh custody before retrying.");
            }

            var row = await unit.StockTransfers.FirstOrDefaultAsync(item => item.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.IssuedAt.HasValue)
            {
                return Fail("Only issued stock can be received.");
            }

            var destination = await ActiveLocationAsync(row.DestinationId, ct).ConfigureAwait(false);
            var location = r.QuarantineLocationId.HasValue ? await ActiveLocationAsync(r.QuarantineLocationId.Value, ct).ConfigureAwait(false) : destination;

            if (destination is null || location is null || location.LegalOwnerId != row.LegalOwnerId || (r.QuarantineLocationId.HasValue && (location.BranchId != destination.BranchId || location.Kind != "Quarantine")))
            {
                return Fail("Receive at the designated destination, or its branch's quarantine location.");
            }

            var ids = r.Lines.Select(item => item.BatchId).ToArray();

            if (ids.Distinct().Count() != ids.Length)
            {
                return Fail("List each received batch once.");
            }

            var batches = await unit.StockBatches.ListAsync(query => query.Where(item => ids.Contains(item.Id) && item.LegalOwnerId == row.LegalOwnerId), ct).ConfigureAwait(false);
            var (positions, consistent) = await PositionsAsync([location.Id], ids, ct).ConfigureAwait(false);

            if (!consistent)
            {
                return Fail("Stock and ledger do not reconcile. Receipt is blocked.");
            }

            var now = Now;
            var date = await BusinessDateAsync(location, now, ct).ConfigureAwait(false);

            if (location.Kind == "Available" && !await ProductsApprovedAsync(batches, ct).ConfigureAwait(false))
            {
                return Fail("A received product is retired or not approved. Receive physical custody into quarantine.");
            }

            foreach (var line in r.Lines)
            {
                var planned = row.Lines.SingleOrDefault(item => item.BatchId == line.BatchId);

                if (planned is null || line.Quantity > planned.Receivable)
                {
                    return Fail("Receipt exceeds the undisputed quantity still in transit.");
                }

                var batch = batches.SingleOrDefault(item => item.Id == line.BatchId);

                if (batch is null || (location.Kind == "Available" && !batch.IsEligible(date)))
                {
                    return Fail("Receive this batch into branch quarantine because its eligibility changed in transit.");
                }

                if (!(positions.GetValueOrDefault((location.Id, line.BatchId)) ?? new StockBalance(location.Id, line.BatchId, Actor)).CanApply(line.Quantity))
                {
                    return Fail("Receipt exceeds supported stock capacity.");
                }
            }

            await unit.InventoryEvents.CreateAsync(new InventoryEvent(r.OperationId, "TransferReceived", row.Id, canonical, Actor, now, r.Reference) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);

            foreach (var line in r.Lines)
            {
                var planned = row.Lines.Single(item => item.BatchId == line.BatchId);
                planned.Receive(line.Quantity);
                await ApplyAsync(positions, location.Id, line.BatchId, line.Quantity, ct).ConfigureAwait(false);
                await unit.StockMovements.CreateAsync(new StockMovement(r.OperationId, row.LegalOwnerId, location.Id, line.BatchId, line.Quantity, planned.ProductSnapshot, planned.BaseUnit, null, Actor, now) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            }

            await unit.StockTransfers.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }
}
