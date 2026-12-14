namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>What completing the posting roles from the pharmacy chart did, and the roles it left for a person to map.</summary>
public sealed record PostingRoleTemplateResponse(IReadOnlyList<string> Mapped, IReadOnlyList<string> AccountsCreated,
    IReadOnlyList<string> Skipped);
