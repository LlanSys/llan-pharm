namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record StockSigningInfo(bool Configured, string KeyId, int MaximumWindowMinutes, int MaximumWindowAllocations = 5000);
