namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record PostingRoleResponse(Guid Id, string Role, Guid AccountId, string AccountCode, string AccountName);
