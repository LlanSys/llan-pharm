namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>The oldest unmatched lines of both sides, the suggested pairs among them, and the latest matches. HasMore tells that lines were left out.</summary>
public sealed record CashMatchingResponse(Guid CashAccountId, IReadOnlyList<StatementLineResponse> StatementLines, IReadOnlyList<CashLedgerLineResponse> LedgerLines,
    IReadOnlyList<MatchSuggestionResponse> Suggestions, IReadOnlyList<BankMatchResponse> RecentMatches, bool HasMore);
