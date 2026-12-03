namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ReviewProductPackChangeRequest(Guid OperationId, bool Approve, string Evidence);
