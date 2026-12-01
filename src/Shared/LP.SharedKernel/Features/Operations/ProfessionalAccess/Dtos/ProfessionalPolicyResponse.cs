namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record ProfessionalPolicyResponse(Guid Id, Guid BranchId, int Version, string Jurisdiction, string ResponsibleActorId, int PharmacistActions, int TechnologistActions, DateTimeOffset ValidFrom, DateTimeOffset ValidUntil, string Rules, string Source, string PreparedBy, DateTimeOffset? ApprovedAt, string? ApprovedBy, string? ReviewEvidence, DateTimeOffset? RevokedAt, string? RevocationReason);
