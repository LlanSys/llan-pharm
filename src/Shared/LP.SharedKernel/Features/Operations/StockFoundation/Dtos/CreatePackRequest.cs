namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreatePackRequest(Guid ProductId, string Name, long UnitsPerPack, string BaseUnit, string? Barcode);
