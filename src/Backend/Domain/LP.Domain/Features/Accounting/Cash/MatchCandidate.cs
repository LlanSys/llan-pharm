namespace LP.Domain.Features.Accounting.Cash;

/// <summary>
/// An unmatched statement or ledger line as the matcher sees it. Text holds its reference and description. A balance brought
/// forward stands for everything before the first statement, so the ledger line it belongs to may be much older.
/// </summary>
public sealed record MatchCandidate(Guid Id, DateOnly Date, decimal Amount, string Text, bool IsBroughtForward = false);
