namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record IssueStockAllocationRequest(Guid OperationId, Guid WindowId, Guid LocationId, Guid BatchId, long Quantity, string Reference);
