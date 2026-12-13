namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record UpdateAccountRequest(string Name, bool RequiresBranch, bool IsActive);
