namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record BranchDutyResponse(Guid Id, Guid BranchId, string ActorId, string Duty, DateTimeOffset GrantedAt, DateTimeOffset ValidUntil, string Reason, DateTimeOffset? RevokedAt, string? RevocationReason, string BranchName);
