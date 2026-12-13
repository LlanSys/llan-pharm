namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record AccountLedgerResponse(Guid AccountId, string Code, string Name, string Type, DateOnly From, DateOnly To,
    decimal OpeningBalance, IReadOnlyList<AccountLedgerRow> Rows, decimal ClosingBalance, bool Truncated);
