namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

public sealed record MatchSuggestionResponse(Guid StatementLineId, Guid LedgerLineId, bool ByReference);
