namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record DispatchStockTransferRequest(Guid OperationId, IReadOnlyList<TransferQuantityLine> Lines);
