namespace LP.UI.Till.Features.Operations.StockAuthority.Models;

internal sealed record CachedStockAllocation(string Id, string ProductName, string Lot, long Quantity,
    string BaseUnit, string ExpiresAt, string State);
