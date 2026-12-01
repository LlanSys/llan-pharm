namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record BranchPermitResponse(Guid Id, Guid BranchId, int Revision, string Premises, string Licence, string Category, DateTimeOffset ValidFrom, DateTimeOffset ValidUntil, string Evidence, string VerifiedBy, DateTimeOffset? RevokedAt, string? RevocationReason);
