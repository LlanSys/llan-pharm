namespace LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;

public sealed record AssignBranchDutyRequest(Guid OperationId, Guid BranchId, string ActorId, string Duty, DateTimeOffset ValidUntil, string Reason);
