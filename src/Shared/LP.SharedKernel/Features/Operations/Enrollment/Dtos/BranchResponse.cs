namespace LP.SharedKernel.Features.Operations.Enrollment.Dtos;

public sealed record BranchResponse(Guid Id, string Code, string Name, bool IsActive);
