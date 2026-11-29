namespace LP.SharedKernel.Features.Operations.Enrollment.Dtos;

public sealed record TillResponse(Guid Id, Guid BranchId, string Name, string Status, DateTimeOffset ExpiresAt, DateTimeOffset? EnrolledAt, DateTimeOffset? RevokedAt);
