namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

public sealed record BankMatchResponse(Guid Id, IReadOnlyList<StatementLineResponse> StatementLines, IReadOnlyList<CashLedgerLineResponse> LedgerLines,
    string CreatedBy, string CreatedByName, DateTimeOffset CreatedAt);
