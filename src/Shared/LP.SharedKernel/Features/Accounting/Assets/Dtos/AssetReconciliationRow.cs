namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>
/// One account at one branch against the register. Kind is Cost (debit positive) or Depreciation (credit positive).
/// </summary>
public sealed record AssetReconciliationRow(Guid AccountId, string Account, Guid? BranchId, string Kind, decimal RegisterBalance,
    decimal LedgerBalance, decimal Difference);
