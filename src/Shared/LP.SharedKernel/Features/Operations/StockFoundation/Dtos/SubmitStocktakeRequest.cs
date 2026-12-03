namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record SubmitStocktakeRequest(Guid OperationId, Guid CheckpointId, IReadOnlyList<CountedStocktakeLine> Lines);
