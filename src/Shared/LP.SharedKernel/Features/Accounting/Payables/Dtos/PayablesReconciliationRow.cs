namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>One payables control account: the suppliers' balances against the ledger balance (credit positive).</summary>
public sealed record PayablesReconciliationRow(Guid AccountId, string Account, int Suppliers, decimal SubledgerBalance, decimal LedgerBalance,
    decimal Difference);
