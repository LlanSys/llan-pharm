using LP.Domain.Features.Operations.StockFoundation.Entities;
namespace LP.Domain.Features.Operations.StockFoundation.Contracts;

public interface IStockLedgerReader
{
    Task<IReadOnlyList<StockBalance>> ReadAllocationBalancesAsync(Guid windowId, CancellationToken ct);
    Task<bool> IsAllocationStockConsistentAsync(Guid windowId, CancellationToken ct);
    Task<bool> HasHeldProductAllocationsAsync(Guid productId, CancellationToken ct);
    Task<StockReorderPosition> ReadReorderPositionAsync(Guid locationId, Guid ownerId, Guid productId,
        DateOnly businessDate, bool allowsUndated, CancellationToken ct);
    Task<IReadOnlyList<StockPosition>> ReadAsync(Guid? locationId, int page, DateOnly? eligibleAfter, CancellationToken ct);
}
