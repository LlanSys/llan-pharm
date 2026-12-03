namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record StartStocktakeRequest(Guid OperationId, Guid LocationId, string Reference, IReadOnlyList<Guid> BatchIds);
