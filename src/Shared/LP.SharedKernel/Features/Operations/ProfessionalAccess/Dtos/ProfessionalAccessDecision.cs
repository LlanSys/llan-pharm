namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record ProfessionalAccessDecision(string ActorId, Guid BranchId, string Action, bool Allowed, string Reason, DateTimeOffset CheckedAt, DateTimeOffset? ValidUntil, Guid? PolicyId, int? PolicyVersion, Guid? CredentialId, Guid? DutyId, Guid? PermitId, bool OfflineAllowed = false);
