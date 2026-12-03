namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreateStockTransferRequest(Guid OperationId, Guid SourceId, Guid DestinationId, string Reference, IReadOnlyList<TransferQuantityLine> Lines);
