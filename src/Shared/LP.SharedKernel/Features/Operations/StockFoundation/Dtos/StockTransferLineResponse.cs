namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record StockTransferLineResponse(Guid BatchId, long Quantity, long Received, string ProductSnapshot, string BaseUnit);
