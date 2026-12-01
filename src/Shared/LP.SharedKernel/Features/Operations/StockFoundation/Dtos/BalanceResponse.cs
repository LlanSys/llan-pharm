namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record BalanceResponse(Guid LocationId, Guid BatchId, long Quantity, long LedgerQuantity, string ProductName, string BaseUnit, DateOnly? ExpiryDate, bool IsBlocked, string LocationKind, long HeldQuantity = 0)
{
    public long UnallocatedQuantity => Quantity - HeldQuantity;
}
