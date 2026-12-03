namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreateStockDocumentRequest(Guid OperationId, Guid LocationId, string Kind, string Reference, string Reason, IReadOnlyList<StockInputLine> Lines);
