namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

public sealed record TrialBalanceRow(Guid AccountId, string Code, string Name, string Type, decimal OpeningDebit, decimal OpeningCredit,
    decimal MovementDebit, decimal MovementCredit, decimal ClosingDebit, decimal ClosingCredit);
