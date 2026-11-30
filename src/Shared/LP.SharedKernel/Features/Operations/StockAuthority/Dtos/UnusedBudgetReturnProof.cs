namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record UnusedBudgetReturnProof(Guid ReturnId, Guid WindowId, Guid DeviceId, Guid InstallationId,
    string ManifestHash, int AllocationCount, string Challenge, string Signature);
