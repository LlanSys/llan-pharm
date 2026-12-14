namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

/// <summary>
/// Stock valuation of one legal owner, or of one branch at the owner's average, with its reconciliation to the inventory
/// control accounts. At owner level <see cref="Difference"/> should be zero; at branch level it shows how far the branch's
/// ledger value has drifted from quantity times the current average.
/// </summary>
public sealed record StockValuationResponse(Guid BookId, Guid? BranchId, IReadOnlyList<StockValuationRow> Rows,
    decimal OnHandValue, decimal InTransitValue, decimal SubledgerValue, decimal ConsumptionAwaitingSale,
    decimal ControlBalance, decimal Difference, int OpenPostings);
