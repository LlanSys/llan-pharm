namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record BranchOptionResponse(Guid Id, string Code, string Name, bool IsActive);
