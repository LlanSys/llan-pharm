namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record ReceiveStockTransferRequest(Guid OperationId, string Reference, IReadOnlyList<TransferQuantityLine> Lines, Guid? QuarantineLocationId = null);
