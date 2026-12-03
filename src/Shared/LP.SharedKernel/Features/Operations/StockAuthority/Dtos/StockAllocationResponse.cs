namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockAllocationResponse(Guid Id, Guid WindowId, Guid DeviceId, Guid LocationId, Guid BatchId, long Quantity, string Reference, DateTimeOffset ExpiresAt, DateTimeOffset? RevokedAt, Guid? BudgetReturnId = null, long ConsumedQuantity = 0, Guid? SettlementId = null, string Purpose = "stock-budget-only");
