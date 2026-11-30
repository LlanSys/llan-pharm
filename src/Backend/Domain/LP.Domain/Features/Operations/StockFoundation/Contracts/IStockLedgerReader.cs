namespace LP.Domain.Features.Operations.StockFoundation.Contracts;

public interface IStockLedgerReader
{
    Task<bool> IsAllocationStockConsistentAsync(Guid windowId, CancellationToken ct);
    Task<IReadOnlyList<StockPosition>> ReadAsync(Guid? locationId, int page, DateOnly? eligibleAfter, CancellationToken ct);
}
