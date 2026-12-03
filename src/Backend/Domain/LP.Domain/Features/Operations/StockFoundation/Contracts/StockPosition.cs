namespace LP.Domain.Features.Operations.StockFoundation.Contracts;

public sealed record StockPosition(Guid LocationId, Guid BatchId, long Quantity, long LedgerQuantity, string ProductName, string BaseUnit, DateOnly? ExpiryDate, bool IsBlocked, string LocationKind, long HeldQuantity = 0)
{
    public long UnallocatedQuantity => Quantity - HeldQuantity;
}
