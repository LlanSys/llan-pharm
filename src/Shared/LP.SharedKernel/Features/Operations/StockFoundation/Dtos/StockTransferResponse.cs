namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record StockTransferResponse(Guid Id, Guid SourceId, Guid DestinationId, string Reference, string CreatedBy, string? ApprovedBy, DateTimeOffset? IssuedAt, IReadOnlyList<StockTransferLineResponse> Lines, DateTimeOffset? CancelledAt, string? CancellationReason);
