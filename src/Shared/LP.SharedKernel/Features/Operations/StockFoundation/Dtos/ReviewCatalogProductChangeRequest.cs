namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ReviewCatalogProductChangeRequest(Guid OperationId, bool Approve, string Evidence);
