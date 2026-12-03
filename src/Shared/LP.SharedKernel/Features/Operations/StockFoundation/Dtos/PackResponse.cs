namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record PackResponse(Guid Id, Guid ProductId, string Name, long UnitsPerPack, string BaseUnit, string? Barcode,
    int Version = 1, Guid? SeriesRootId = null, DateTimeOffset? EndedAt = null);
