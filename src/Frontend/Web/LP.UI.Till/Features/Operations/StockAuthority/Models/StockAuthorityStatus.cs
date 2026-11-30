namespace LP.UI.Till.Features.Operations.StockAuthority.Models;

internal sealed record StockAuthorityStatus(bool Cached, bool Blocked, string Message,
    IReadOnlyList<CachedStockAllocation> Items, int Page, bool HasMore, string? LastContact = null);
