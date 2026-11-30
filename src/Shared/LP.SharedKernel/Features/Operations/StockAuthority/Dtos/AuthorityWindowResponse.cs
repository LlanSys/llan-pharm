namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record AuthorityWindowResponse(Guid Id, Guid DeviceId, Guid BranchId, string Reference, DateTimeOffset StartsAt, DateTimeOffset ExpiresAt, DateTimeOffset? ClosedAt);
