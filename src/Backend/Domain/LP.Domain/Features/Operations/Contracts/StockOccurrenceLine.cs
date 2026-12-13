namespace LP.Domain.Features.Operations.Contracts;

/// <param name="Delta">Base units added (positive) or removed (negative) at the branch.</param>
/// <param name="UnitCost">The source's cost per base unit: opening stock and receipts only.</param>
/// <param name="ReasonCode">A stocktake line's variance reason code; null otherwise.</param>
public sealed record StockOccurrenceLine(Guid BranchId, Guid ProductId, string Product, string BaseUnit, long Delta,
    decimal? UnitCost, string? ReasonCode);
