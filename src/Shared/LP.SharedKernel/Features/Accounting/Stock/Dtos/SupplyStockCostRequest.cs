namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

/// <summary>A unit cost per base unit for a product the ledger has no cost for yet. Audited on the posting line.</summary>
public sealed record SupplyStockCostRequest(Guid ProductId, decimal UnitCost);
