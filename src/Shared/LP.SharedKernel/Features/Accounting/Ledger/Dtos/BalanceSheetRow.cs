namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>A balance-sheet line. Earnings not yet closed to retained earnings have no account of their own.</summary>
public sealed record BalanceSheetRow(string Section, Guid? AccountId, string Code, string Name, decimal Amount, decimal Comparative);
