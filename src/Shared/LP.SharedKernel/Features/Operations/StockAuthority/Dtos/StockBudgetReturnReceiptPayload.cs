namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockBudgetReturnReceiptPayload(int SchemaVersion, string Purpose, Guid ReturnId, Guid WindowId,
    Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, string ManifestHash, int AllocationCount,
    DateTimeOffset CompletedAt, string PolicyVersion);
