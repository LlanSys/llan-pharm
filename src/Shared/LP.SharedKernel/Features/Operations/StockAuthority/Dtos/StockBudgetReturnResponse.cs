namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockBudgetReturnResponse(Guid Id, Guid WindowId, Guid DeviceId, int AllocationCount,
    DateTimeOffset CompletedAt, string CompletedBy, string Reason);
