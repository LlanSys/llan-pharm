namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record StockInputLine(Guid BatchId, long Quantity, Guid? PackId, decimal BaseUnitCost);
