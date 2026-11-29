namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record StockDocumentResponse(Guid Id, Guid LocationId, string Kind, string Reference, string Reason, string CreatedBy, string? PostedBy, string? ApprovalEvidence, IReadOnlyList<StockDocumentLineResponse> Lines, DateTimeOffset? CancelledAt, string? CancellationReason);
