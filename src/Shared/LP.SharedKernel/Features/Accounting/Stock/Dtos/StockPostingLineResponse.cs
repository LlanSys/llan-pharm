namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public sealed record StockPostingLineResponse(Guid BranchId, Guid ProductId, string Product, string BaseUnit, long Delta,
    decimal? UnitCost, string? ReasonCode, decimal? SuppliedUnitCost, string? SuppliedBy);
