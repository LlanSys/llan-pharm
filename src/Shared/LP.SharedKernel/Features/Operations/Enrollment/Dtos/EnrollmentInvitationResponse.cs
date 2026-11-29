namespace LP.SharedKernel.Features.Operations.Enrollment.Dtos;

public sealed record EnrollmentInvitationResponse(Guid TenantId, Guid BranchId, Guid DeviceId, string Token, DateTimeOffset ExpiresAt);
