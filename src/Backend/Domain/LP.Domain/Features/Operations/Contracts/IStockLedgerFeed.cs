namespace LP.Domain.Features.Operations.Contracts;

/// <summary>
/// Read-only feed of committed stock occurrences for the ledger. Operations owns the facts; Accounting keeps its own
/// cursor and never writes back. Only occurrences that change the quantity or custody of stock are returned.
/// </summary>
public interface IStockLedgerFeed
{
    /// <summary>
    /// Reads occurrences recorded after <paramref name="after"/> and no later than <paramref name="until"/>, oldest
    /// first. <see cref="StockFeedPage.ScannedThrough"/> is where the next read starts, including when every event in
    /// the page had no stock effect.
    /// </summary>
    Task<StockFeedPage> ReadAsync(DateTimeOffset after, DateTimeOffset until, int take, CancellationToken ct);
}
