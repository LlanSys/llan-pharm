namespace LP.SharedKernel.Features.Accounting.Stock.Dtos;

public sealed record StockValuationRow(Guid ProductId, string Product, string BaseUnit, long Quantity, long InTransitQuantity,
    decimal? AverageCost, decimal Value);
