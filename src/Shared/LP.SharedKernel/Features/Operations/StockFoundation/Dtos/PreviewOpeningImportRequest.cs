namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record PreviewOpeningImportRequest(Guid OperationId, Guid LocationId, string Reference, string Reason, IReadOnlyList<OpeningImportRow> Rows);
