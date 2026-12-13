namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record SetPostingRoleRequest(string Role, Guid AccountId);
