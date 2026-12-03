namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record StocktakeLineResponse(Guid BatchId, string Lot, string Description, string BaseUnit,
    long? CutoffQuantity, long? NetMovementsToObservation, long? ExpectedAtObservation, long? CountedQuantity,
    long? Variance, string? Reason);
