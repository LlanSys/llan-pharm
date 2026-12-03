using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.Application.Features.Operations.StockFoundation;

internal sealed partial class StockFoundationHandler
{
    public Task<AppResponse<ReorderProposalResponse>> Handle(GetReorderProposalQuery query, CancellationToken ct)
    {
        return unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockTenantAsync(ct).ConfigureAwait(false);
            var location = await ActiveLocationAsync(query.LocationId, ct).ConfigureAwait(false);
            var product = await unit.CatalogProducts.FirstOrDefaultAsync(x => x.Id == query.ProductId
                && x.ApprovedAt.HasValue && x.RetiredAt == null, ct).ConfigureAwait(false);

            if (location is not { Kind: "Available" } || product is null)
            {
                return AppResponses.Failure<ReorderProposalResponse>("Select an active available location and approved current product.");
            }

            var now = Now;
            var date = await BusinessDateAsync(location, now, ct).ConfigureAwait(false);
            var stock = await unit.StockLedger.ReadReorderPositionAsync(location.Id, location.LegalOwnerId,
                product.Id, date, product.AllowsUndatedLots, ct).ConfigureAwait(false);

            // A disconnected device can still be holding unsynchronized quantities after its grant has expired.
            var open = await unit.AuthorityWindows.FirstOrDefaultAsync(q => q.Where(x => x.BranchId == location.BranchId
                && x.Purpose == "inventory-consumption" && x.ClosedAt == null)
                .GroupBy(_ => 1).Select(group => new
                {
                    Count = group.Count(),
                    Expired = group.Count(x => x.ExpiresAt <= now)
                }), ct).ConfigureAwait(false);

            var latestSettlement = await unit.AuthorityWindows.FirstOrDefaultAsync(q => q
                .Where(x => x.BranchId == location.BranchId && (x.SettlementId != null || x.BudgetReturnId != null))
                .OrderByDescending(x => x.ClosedAt).Select(x => x.ClosedAt), ct).ConfigureAwait(false);

            var multiple = product.SupplyPackUnits ?? product.SealedContainerUnits ?? 1;
            var incomplete = !stock.IsConsistent ? "The stock ledger does not reconcile."
                : open is { Count: > 0 } ? "Till stock activity is unsettled. Synchronize and settle the open windows before relying on a reorder quantity."
                : product.WholeContainerOnly && product.SealedContainerUnits is null ? "The product's container quantity requires review."
                : null;

            var usable = stock.Available + stock.EligibleInbound;
            decimal? proposed = incomplete is null
                ? usable >= query.Minimum ? 0 : decimal.Ceiling((query.Target - usable) / multiple) * multiple
                : null;

            return AppResponses.Success(new ReorderProposalResponse(location.Id, product.Id, product.Name, product.BaseUnit, now,
                query.Minimum, query.Target, stock.EligibleOnHand, stock.ReservedForTills, stock.Available, stock.EligibleInbound,
                stock.UnresolvedInbound, stock.PlannedInbound, stock.PendingReceipts, open?.Count ?? 0, open?.Expired ?? 0,
                latestSettlement, multiple, proposed, incomplete));
        }, ct);
    }
}
