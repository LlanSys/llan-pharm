using LP.Domain.Features.Operations.StockFoundation.Entities;
using LP.Domain.Features.Operations.StockFoundation.Contracts;
using LP.Persistence.Features.Operations.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.Operations.StockFoundation.Repositories;

internal sealed partial class StockLedgerReader(OperationsDBContext db) : IStockLedgerReader
{
    public async Task<IReadOnlyList<StockPosition>> ReadAsync(Guid? locationId, int page, DateOnly? eligibleAfter, CancellationToken ct)
    {
        var ledger = db.StockMovements.GroupBy(item => new { item.LocationId, item.BatchId })
            .Select(group => new { group.Key.LocationId, group.Key.BatchId, Quantity = (long?)group.Sum(item => item.Delta) });
        // Issued allocations stay held through expiry/revocation until future reconciliation settles them.
        var held = db.StockAllocations.Where(x => !x.Window.BudgetReturnId.HasValue && !x.Window.SettlementId.HasValue).GroupBy(item => new { item.LocationId, item.BatchId })
            .Select(group => new { group.Key.LocationId, group.Key.BatchId, Quantity = (long?)group.Sum(item => item.Quantity - item.ConsumedQuantity) });

        var keys = db.StockBalances.Select(item => new { item.LocationId, item.BatchId })
            .Union(db.StockMovements.Select(item => new { item.LocationId, item.BatchId }));
        // Historical reconciliation must survive catalog retirement; tenant predicates remain explicit.
        var locations = db.StockLocations.IgnoreQueryFilters().Where(item => item.TenantId == db.CurrentTenantId);
        var batches = db.StockBatches.IgnoreQueryFilters().Where(item => item.TenantId == db.CurrentTenantId);
        var products = db.CatalogProducts.IgnoreQueryFilters().Where(item => item.TenantId == db.CurrentTenantId);
        var query =
            from key in keys
            join balance in db.StockBalances on key equals new
            {
                balance.LocationId,
                balance.BatchId
            } into balances
            from balance in balances.DefaultIfEmpty()
            join history in ledger on key equals new
            {
                history.LocationId,
                history.BatchId
            } into histories
            from history in histories.DefaultIfEmpty()
            join reservation in held on key equals new
            {
                reservation.LocationId,
                reservation.BatchId
            } into reservations
            from reservation in reservations.DefaultIfEmpty()
            join location in locations on key.LocationId equals location.Id
            join branch in db.Branches on location.BranchId equals branch.Id
            join batch in batches on key.BatchId equals batch.Id
            join product in products on batch.ProductId equals product.Id
            where !locationId.HasValue || location.Id == locationId.Value
            where !eligibleAfter.HasValue || (branch.IsActive && !location.IsDeleted && !batch.IsDeleted
                && !product.IsDeleted && product.ApprovedAt.HasValue && product.RetiredAt == null && location.Kind == "Available"
                && !batch.IsBlocked && (batch.ExpiryDate > eligibleAfter.Value || (batch.ExpiryDate == null && product.AllowsUndatedLots))
                && balance.Quantity > (reservation.Quantity ?? 0))
            orderby batch.ExpiryDate == null, batch.ExpiryDate, location.Id, batch.Id
            select new StockPosition(location.Id, batch.Id, balance == null ? 0 : balance.Quantity,
                history.Quantity ?? 0, product.Name, product.BaseUnit, batch.ExpiryDate,
                batch.IsBlocked, location.Kind, reservation.Quantity ?? 0);

        return await query.Skip(page * 50).Take(51).ToListAsync(ct).ConfigureAwait(false);
    }
    public async Task<IReadOnlyList<StockBalance>> ReadAllocationBalancesAsync(Guid windowId, CancellationToken ct)
    {
        var pairs = db.StockAllocations.Where(x => x.WindowId == windowId).Select(x => new { x.LocationId, x.BatchId }).Distinct();
        var query = from pair in pairs join balance in db.StockBalances.AsTracking() on pair equals new { balance.LocationId, balance.BatchId } select balance;
        return await query.ToListAsync(ct).ConfigureAwait(false);
    }
    public Task<bool> HasHeldProductAllocationsAsync(Guid productId, CancellationToken ct)
    {
        return (from allocation in db.StockAllocations
                join batch in db.StockBatches on allocation.BatchId equals batch.Id
                where batch.ProductId == productId && allocation.Window.BudgetReturnId == null
                    && allocation.Window.SettlementId == null && allocation.Quantity > allocation.ConsumedQuantity
                select allocation.Id).AnyAsync(ct);
    }

    public async Task<bool> IsAllocationStockConsistentAsync(Guid windowId, CancellationToken ct)
    {
        var pairs = db.StockAllocations.Where(x => x.WindowId == windowId).Select(x => new { x.LocationId, x.BatchId }).Distinct();
        var ledger = db.StockMovements.GroupBy(x => new { x.LocationId, x.BatchId })
            .Select(g => new { g.Key.LocationId, g.Key.BatchId, Quantity = (long?)g.Sum(x => x.Delta) });

        var held = db.StockAllocations.Where(x => !x.Window.BudgetReturnId.HasValue && !x.Window.SettlementId.HasValue).GroupBy(x => new { x.LocationId, x.BatchId })
            .Select(g => new { g.Key.LocationId, g.Key.BatchId, Quantity = (long?)g.Sum(x => x.Quantity - x.ConsumedQuantity) });

        var positions = from pair in pairs
                        join balance in db.StockBalances on pair equals new
                        {
                            balance.LocationId,
                            balance.BatchId
                        } into balances
                        from balance in balances.DefaultIfEmpty()
                        join history in ledger on pair equals new
                        {
                            history.LocationId,
                            history.BatchId
                        } into histories
                        from history in histories.DefaultIfEmpty()
                        join reservation in held on pair equals new
                        {
                            reservation.LocationId,
                            reservation.BatchId
                        } into reservations
                        from reservation in reservations.DefaultIfEmpty()
                        select new
                        {
                            Quantity = balance == null ? 0 : balance.Quantity,
                            Ledger = history.Quantity ?? 0,
                            Held = reservation.Quantity ?? 0
                        };

        return !await positions.AnyAsync(x => x.Quantity != x.Ledger || x.Held > x.Quantity, ct).ConfigureAwait(false);
    }

}
