namespace LP.SharedKernel.Features.Operations.Enrollment.Dtos;

public sealed record RedeemEnrollmentRequest(Guid DeviceId, Guid InstallationId, string Token, string PublicKey, string Signature);
