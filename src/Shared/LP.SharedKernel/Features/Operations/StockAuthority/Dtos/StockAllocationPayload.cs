namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockAllocationPayload(int SchemaVersion, string Purpose, Guid GrantId, Guid WindowId, Guid TenantId, Guid LegalOwnerId, Guid BranchId, Guid DeviceId, Guid InstallationId, string DeviceKeyHash, Guid LocationId, Guid ProductId, Guid BatchId, long Quantity, string ProductName, string BaseUnit, string Lot, DateOnly? ExpiryDate, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt, string PolicyVersion,
    long? SupplyIncrement = null)
{
    public bool HasSupportedInventoryTerms()
    {
        return PolicyVersion switch
        {
            "inventory-12h-v1" => ExpiryDate.HasValue && SupplyIncrement is null,
            "inventory-12h-v2" => SupplyIncrement is >= 1 and <= 1_000_000_000 && Quantity % SupplyIncrement == 0,
            _ => false
        };
    }
}
