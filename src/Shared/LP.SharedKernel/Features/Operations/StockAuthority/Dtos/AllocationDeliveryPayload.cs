namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record AllocationDeliveryPayload(int SchemaVersion, string Purpose, Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, string RequestHash, DateTimeOffset ServerUtc, int Page, bool HasMore, IReadOnlyList<AllocationDeliveryItem> Items);
