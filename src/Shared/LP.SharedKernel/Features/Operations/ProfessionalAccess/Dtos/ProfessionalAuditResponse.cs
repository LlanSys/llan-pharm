namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record ProfessionalAuditResponse(Guid Id, Guid EntityId, Guid? BranchId, string Kind, string ActorId, DateTimeOffset OccurredAt);
