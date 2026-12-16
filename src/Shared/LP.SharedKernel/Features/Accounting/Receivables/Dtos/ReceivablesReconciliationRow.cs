namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>
/// One control account against its customers. Kind is Receivables (what customers owe, debit positive) or Deposits (what is held for
/// them, credit positive).
/// </summary>
public sealed record ReceivablesReconciliationRow(Guid AccountId, string Account, string Kind, decimal SubledgerBalance, decimal LedgerBalance,
    decimal Difference);
