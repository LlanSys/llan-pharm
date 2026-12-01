namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record ProfessionalCredentialResponse(Guid Id, Guid IdentityId, string ActorId, string Kind, string Registration, int Revision, string Licence, DateTimeOffset ValidFrom, DateTimeOffset ValidUntil, string Evidence, string VerifiedBy, DateTimeOffset VerifiedAt, DateTimeOffset? RevokedAt, string? RevocationReason, DateTimeOffset? IdentityRetiredAt, string? IdentityRetirementReason);
