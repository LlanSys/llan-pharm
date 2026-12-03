namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record StocktakeCheckpointRequest(Guid OperationId, Guid PreviousCheckpointId);
