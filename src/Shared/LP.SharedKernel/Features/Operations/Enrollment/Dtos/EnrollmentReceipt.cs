namespace LP.SharedKernel.Features.Operations.Enrollment.Dtos;

public sealed record EnrollmentReceipt(Guid TenantId, Guid BranchId, Guid DeviceId, Guid InstallationId, string BranchName, string DeviceName, DateTimeOffset EnrolledAt);
