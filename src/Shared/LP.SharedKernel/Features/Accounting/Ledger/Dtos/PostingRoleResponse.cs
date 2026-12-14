namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>
/// A posting role of a set of books. An unmapped role has no id or account: postings to it fail until it is mapped.
/// TemplateAccountCode is the account the pharmacy chart uses for the role.
/// </summary>
public sealed record PostingRoleResponse(Guid? Id, string Role, Guid? AccountId, string? AccountCode, string? AccountName,
    string? TemplateAccountCode);
