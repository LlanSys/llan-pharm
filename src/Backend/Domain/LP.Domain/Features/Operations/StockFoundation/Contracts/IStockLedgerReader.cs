namespace LP.Domain.Features.Operations.StockFoundation.Contracts;
public interface IStockLedgerReader
{
    Task<IReadOnlyList<StockPosition>> ReadAsync(Guid? locationId, int page, DateOnly? eligibleAfter, CancellationToken ct);
}
