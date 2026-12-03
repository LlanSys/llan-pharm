namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ReviewStocktakeRequest(Guid OperationId, bool Approve, string Evidence,
    IReadOnlyList<StocktakeVarianceReason>? Reasons = null);
