namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record StockTransferLineResponse(Guid BatchId, long Quantity, long Received, string ProductSnapshot, string BaseUnit,
    long? Dispatched = null, long Disputed = 0, long Lost = 0)
{
    public long InTransit => (Dispatched ?? Quantity) - Received - Lost;
    public long Receivable => InTransit - Disputed;
}
