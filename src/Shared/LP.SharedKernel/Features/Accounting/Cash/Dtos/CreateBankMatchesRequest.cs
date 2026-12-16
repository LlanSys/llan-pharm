namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>One or more matches, saved together or not at all.</summary>
public sealed record CreateBankMatchesRequest(IReadOnlyList<BankMatchGroup> Matches);
