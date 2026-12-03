namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ReportTransferDiscrepancyRequest(Guid OperationId, Guid BatchId, long Quantity, string Reference, string Reason);
