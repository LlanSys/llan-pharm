namespace LP.SharedKernel.Features.Operations.Enrollment.Dtos;

public sealed record EnrollmentAuditResponse(Guid Id, Guid BranchId, Guid? DeviceId, string Action, string ActorId, DateTimeOffset OccurredAt, string? Reason);
