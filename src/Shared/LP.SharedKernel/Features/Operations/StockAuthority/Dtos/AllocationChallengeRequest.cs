namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record AllocationChallengeRequest(Guid DeviceId, Guid InstallationId, int Page = 0, Guid? WindowId = null);
