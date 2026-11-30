namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockAllocationPayload(int SchemaVersion, string Purpose, Guid GrantId, Guid WindowId, Guid TenantId, Guid LegalOwnerId, Guid BranchId, Guid DeviceId, Guid InstallationId, string DeviceKeyHash, Guid LocationId, Guid ProductId, Guid BatchId, long Quantity, string ProductName, string BaseUnit, string Lot, DateOnly ExpiryDate, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt, string PolicyVersion);
