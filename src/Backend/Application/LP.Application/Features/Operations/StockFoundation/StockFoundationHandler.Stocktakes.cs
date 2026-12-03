using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<Guid>> Handle(StartStocktakeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            const string kind = "StocktakeOpened";
            var canonical = Canonical(request);
            var replay = await InventoryWorkReplayAsync(request.OperationId, kind, request.OperationId, canonical, ct)
                .ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            var location = await ActiveLocationAsync(request.LocationId, ct).ConfigureAwait(false);

            if (location is null)
            {
                return Fail("Select an active location in this chain.");
            }

            var reference = request.Reference.Trim().ToUpperInvariant();

            if (await unit.Stocktakes.AnyAsync(x => x.LocationId == location.Id
                && (x.ReviewedAt == null || x.Reference == reference), ct).ConfigureAwait(false))
            {
                return Fail("This location already has an open stocktake or has used this reference.");
            }

            var ids = request.BatchIds.ToArray();
            var batches = await unit.StockBatches.ListAsync(q => q.Where(x => ids.Contains(x.Id)
                && x.LegalOwnerId == location.LegalOwnerId), ct).ConfigureAwait(false);

            if (batches.Count != ids.Length)
            {
                return Fail("Every counted batch must belong to the location's legal owner.");
            }

            if (await HasUnsettledCountStockAsync(location.Id, ids, ct).ConfigureAwait(false))
            {
                return Fail("Settle outstanding offline stock authority for the counted batches before starting.");
            }

            var (positions, consistent) = await PositionsAsync([location.Id], ids, ct).ConfigureAwait(false);

            if (!consistent)
            {
                return Fail("The stock projection does not reconcile with the ledger.");
            }

            var sequence = await MovementCountsAsync(location.Id, ids, ct).ConfigureAwait(false);
            var productIds = batches.Select(x => x.ProductId).Distinct().ToArray();
            var products = (await unit.CatalogProducts.ListAsync(q => q.Where(x => productIds.Contains(x.Id)), ct)
                .ConfigureAwait(false)).ToDictionary(x => x.Id);

            if (products.Count != productIds.Length)
            {
                return Fail("The counted batches must have catalog identities.");
            }

            var now = Now;
            var row = new Stocktake(request.OperationId, location.Id, reference, Actor, now) { TenantId = tenant.TenantId };

            foreach (var batch in batches)
            {
                row.Lines.Add(new StocktakeLine(row.Id, batch, products[batch.ProductId],
                    positions.GetValueOrDefault((location.Id, batch.Id))?.Quantity ?? 0,
                    sequence.GetValueOrDefault(batch.Id), Actor)
                {
                    TenantId = tenant.TenantId
                });
            }

            await unit.Stocktakes.CreateAsync(row, ct).ConfigureAwait(false);
            await RecordInventoryWorkAsync(request.OperationId, kind, row.Id, canonical, now, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(RefreshStocktakeCheckpointCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            const string kind = "StocktakeCheckpoint";
            var canonical = Canonical(request);
            var replay = await InventoryWorkReplayAsync(request.OperationId, kind, command.Id, canonical, ct)
                .ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            var row = await unit.Stocktakes.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.CanCount(Actor) || row.CheckpointId != request.PreviousCheckpointId)
            {
                return Fail("Only the original counter can refresh the current open checkpoint.");
            }

            var ids = row.Lines.Select(x => x.BatchId).ToArray();

            if (await HasUnsettledCountStockAsync(row.LocationId, ids, ct).ConfigureAwait(false))
            {
                return Fail("Settle offline stock authority for these batches before counting again.");
            }

            var (positions, consistent) = await PositionsAsync([row.LocationId], ids, ct).ConfigureAwait(false);

            if (!consistent)
            {
                return Fail("The stock projection does not reconcile with the ledger.");
            }

            var sequence = await MovementCountsAsync(row.LocationId, ids, ct).ConfigureAwait(false);

            foreach (var line in row.Lines)
            {
                var quantity = positions.GetValueOrDefault((row.LocationId, line.BatchId))?.Quantity ?? 0;
                line.SetCheckpoint(quantity, sequence.GetValueOrDefault(line.BatchId));
            }

            var now = Now;
            row.SetCheckpoint(request.OperationId, now);
            await unit.Stocktakes.UpdateAsync(row, ct).ConfigureAwait(false);
            await RecordInventoryWorkAsync(request.OperationId, kind, row.Id, canonical, now, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(SubmitStocktakeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            const string kind = "StocktakeCounted";
            var canonical = Canonical(request);
            var replay = await InventoryWorkReplayAsync(request.OperationId, kind, command.Id, canonical, ct)
                .ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            var row = await unit.Stocktakes.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.CanCount(Actor) || row.CheckpointId != request.CheckpointId)
            {
                return Fail("The count or observation checkpoint is no longer available to this counter.");
            }

            var ids = row.Lines.Select(x => x.BatchId).ToArray();

            if (request.Lines.Count != ids.Length || !ids.ToHashSet().SetEquals(request.Lines.Select(x => x.BatchId)))
            {
                return Fail("Enter one observation for every scoped batch, including an explicit zero for an empty batch.");
            }

            if (await HasUnsettledCountStockAsync(row.LocationId, ids, ct).ConfigureAwait(false))
            {
                return Fail("Offline stock authority is unsettled. Settle it, refresh the checkpoint, and count again.");
            }

            var sequence = await MovementCountsAsync(row.LocationId, ids, ct).ConfigureAwait(false);

            if (row.Lines.Any(x => x.ObservationMovementCount != sequence.GetValueOrDefault(x.BatchId)))
            {
                return Fail("Stock moved during the observation. Refresh the checkpoint and count every scoped batch again.");
            }

            var counted = request.Lines.ToDictionary(x => x.BatchId);

            foreach (var line in row.Lines)
            {
                line.Count(counted[line.BatchId].Quantity);
            }

            var now = Now;
            row.Submit(now);
            await unit.Stocktakes.UpdateAsync(row, ct).ConfigureAwait(false);
            await RecordInventoryWorkAsync(request.OperationId, kind, row.Id, canonical, now, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public Task<AppResponse<Guid>> Handle(ReviewStocktakeCommand command, CancellationToken ct)
    {
        return WriteAsync(async () =>
        {
            var request = command.Request;
            const string kind = "StocktakeReviewed";
            var canonical = Canonical(request);
            var replay = await InventoryWorkReplayAsync(request.OperationId, kind, command.Id, canonical, ct)
                .ConfigureAwait(false);

            if (replay is not null)
            {
                return replay;
            }

            var row = await unit.Stocktakes.FirstOrDefaultAsync(x => x.Id == command.Id, ct).ConfigureAwait(false);

            if (row is null || !row.CanReview(Actor, request.Approve))
            {
                return Fail("A different authorized reviewer must decide an open stocktake. Approval requires a submitted count.");
            }

            var now = Now;

            if (request.Approve)
            {
                var blocked = await ApplyStocktakeVarianceAsync(row, request, kind, canonical, now, ct).ConfigureAwait(false);

                if (blocked is not null)
                {
                    return blocked;
                }
            }
            else
            {
                await RecordInventoryWorkAsync(request.OperationId, kind, row.Id, canonical, now, ct).ConfigureAwait(false);
            }

            row.Review(Actor, request.Approve, request.Evidence, now);
            await unit.Stocktakes.UpdateAsync(row, ct).ConfigureAwait(false);
            return await SaveAsync(row.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    private async Task<AppResponse<Guid>?> ApplyStocktakeVarianceAsync(Stocktake row, ReviewStocktakeRequest request,
        string kind, string canonical, DateTimeOffset now, CancellationToken ct)
    {
        var variances = row.Lines.Where(x => x.Variance != 0).ToArray();
        var reasons = request.Reasons ?? [];

        if (variances.Length != reasons.Count || !variances.Select(x => x.BatchId).ToHashSet().SetEquals(reasons.Select(x => x.BatchId)))
        {
            return Fail("Choose one variance reason for every nonzero difference.");
        }

        var location = await ActiveLocationAsync(row.LocationId, ct).ConfigureAwait(false);

        if (location is null)
        {
            return Fail("The count location or its ownership is unavailable.");
        }

        var ids = row.Lines.Select(x => x.BatchId).ToArray();
        var (positions, consistent) = await PositionsAsync([location.Id], ids, ct).ConfigureAwait(false);

        if (!consistent || await HasUnsettledCountStockAsync(location.Id, ids, ct).ConfigureAwait(false))
        {
            return Fail("Reconcile the stock ledger and settle offline stock authority before approving the count.");
        }

        if (location.Kind == "Available" && variances.Any(x => x.Variance > 0))
        {
            var additions = variances.Where(x => x.Variance > 0).Select(x => x.BatchId).ToArray();
            var batches = await unit.StockBatches.ListAsync(q => q.Where(x => additions.Contains(x.Id)
                && x.LegalOwnerId == location.LegalOwnerId), ct).ConfigureAwait(false);

            var today = await BusinessDateAsync(location, now, ct).ConfigureAwait(false);

            if (batches.Count != additions.Length || batches.Any(x => !x.IsEligible(today))
                || !await ProductsApprovedAsync(batches, ct).ConfigureAwait(false))
            {
                return Fail("A batch is no longer eligible for available storage. Review and record its physical custody in quarantine.");
            }
        }

        if (variances.Any(line => positions.TryGetValue((location.Id, line.BatchId), out var balance)
            ? !balance.CanApply(line.Variance)
            : line.Variance < 0))
        {
            return Fail("Applying the variance to the latest stock would create negative stock or overflow. Review a new count.");
        }

        await RecordInventoryWorkAsync(request.OperationId, kind, row.Id, canonical, now, ct).ConfigureAwait(false);

        var byBatch = reasons.ToDictionary(x => x.BatchId);

        foreach (var line in variances)
        {
            line.SetVarianceReason(byBatch[line.BatchId].Code);
            await ApplyAsync(positions, location.Id, line.BatchId, line.Variance, ct).ConfigureAwait(false);
            await unit.StockMovements.CreateAsync(new StockMovement(request.OperationId, location.LegalOwnerId,
                location.Id, line.BatchId, line.Variance, line.Description, line.BaseUnit, null, Actor, now)
            {
                TenantId = tenant.TenantId
            }, ct).ConfigureAwait(false);
        }

        return null;
    }

    public async Task<AppResponse<PageResponse<StocktakeSummary>>> Handle(GetStocktakesQuery query, CancellationToken ct)
    {
        var rows = await unit.Stocktakes.ListAsync(q => q.Where(x => x.LocationId == query.LocationId)
            .OrderByDescending(x => x.Id).Skip(query.Page * 50).Take(51)
            .Select(x => new StocktakeSummary(x.Id, x.LocationId, x.Reference, x.CreatedBy, x.Cutoff,
                x.SubmittedAt, x.ReviewedAt, x.Approved)), ct).ConfigureAwait(false);

        return AppResponses.Success(Page(rows));
    }

    public async Task<AppResponse<StocktakeResponse>> Handle(GetStocktakeQuery query, CancellationToken ct)
    {
        var row = await unit.Stocktakes.FirstOrDefaultAsync(x => x.Id == query.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return AppResponses.Failure<StocktakeResponse>("The stocktake is unavailable.");
        }

        var summary = new StocktakeSummary(row.Id, row.LocationId, row.Reference, row.CreatedBy, row.Cutoff,
            row.SubmittedAt, row.ReviewedAt, row.Approved);

        var revealed = row.SubmittedAt.HasValue;
        var lines = row.Lines.OrderBy(x => x.Description).ThenBy(x => x.Lot)
            .Select(x => new StocktakeLineResponse(x.BatchId, x.Lot, x.Description, x.BaseUnit,
                revealed ? x.CutoffQuantity : null, revealed ? x.ObservationExpected - x.CutoffQuantity : null,
                revealed ? x.ObservationExpected : null, x.CountedQuantity, revealed ? x.Variance : null, x.Reason))
            .ToArray();

        return AppResponses.Success(new StocktakeResponse(summary, row.CheckpointId, row.CheckpointAt,
            row.ReviewedBy, row.ReviewEvidence, lines));
    }

    private Task<bool> HasUnsettledCountStockAsync(Guid locationId, Guid[] ids, CancellationToken ct)
    {
        return unit.StockAllocations.AnyAsync(x => x.LocationId == locationId && ids.Contains(x.BatchId)
            && x.Window.BudgetReturnId == null && x.Window.SettlementId == null, ct);
    }

    private async Task<Dictionary<Guid, long>> MovementCountsAsync(Guid locationId, Guid[] ids, CancellationToken ct)
    {
        // A monotonic movement count detects offsetting transactions and works even when posting clocks coincide.
        var rows = await unit.StockMovements.ListAsync(q => q.Where(x => x.LocationId == locationId && ids.Contains(x.BatchId))
            .GroupBy(x => x.BatchId).Select(group => new { BatchId = group.Key, Count = group.LongCount() }), ct)
            .ConfigureAwait(false);

        return rows.ToDictionary(x => x.BatchId, x => x.Count);
    }

    private async Task<AppResponse<Guid>?> InventoryWorkReplayAsync(Guid id, string kind, Guid sourceId, string canonical,
        CancellationToken ct)
    {
        var prior = await unit.InventoryEvents.FirstOrDefaultAsync(x => x.Id == id, ct).ConfigureAwait(false);

        if (prior is not null)
        {
            return prior.Kind == kind && prior.SourceId == sourceId && prior.Canonical == canonical && prior.CreatedBy == Actor
                ? AppResponses.Success(sourceId)
                : Fail("That operation identifier belongs to different work.");
        }

        if (await unit.StockDocuments.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await unit.StockTransfers.AnyAsync(x => x.Id == id, ct).ConfigureAwait(false)
            || await AuthorityOperationTakenAsync(id, ct).ConfigureAwait(false))
        {
            return Fail("That operation identifier is already in use.");
        }

        return null;
    }

    private async Task RecordInventoryWorkAsync(Guid id, string kind, Guid sourceId, string canonical,
        DateTimeOffset now, CancellationToken ct)
    {
        await unit.InventoryEvents.CreateAsync(new InventoryEvent(id, kind, sourceId, canonical, Actor, now)
        {
            TenantId = tenant.TenantId
        }, ct).ConfigureAwait(false);
    }
}
