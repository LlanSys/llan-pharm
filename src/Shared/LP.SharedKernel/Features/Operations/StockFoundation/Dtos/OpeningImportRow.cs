namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record OpeningImportRow(string Sku, string Lot, DateOnly ExpiryDate, long BaseQuantity, decimal BaseUnitCost);
