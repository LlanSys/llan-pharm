namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record DraftProfessionalPolicyRequest(Guid OperationId, Guid BranchId, int Version, string ResponsibleActorId, int PharmacistActions, int TechnologistActions, DateTimeOffset ValidFrom, DateTimeOffset ValidUntil, string Rules, string Source);
