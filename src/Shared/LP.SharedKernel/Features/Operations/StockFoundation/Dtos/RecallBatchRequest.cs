namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record RecallBatchRequest(Guid OperationId, string Reference, string Reason);
