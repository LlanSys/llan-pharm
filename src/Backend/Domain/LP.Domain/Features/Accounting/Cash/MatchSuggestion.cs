namespace LP.Domain.Features.Accounting.Cash;

public sealed record MatchSuggestion(Guid StatementLineId, Guid LedgerLineId, bool ByReference);
