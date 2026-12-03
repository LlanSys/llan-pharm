namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record TransferDiscrepancyResponse(Guid Id, Guid BatchId, string ProductSnapshot, long Quantity, string Reference,
    string Reason, string ReportedBy, DateTimeOffset ReportedAt, bool? ConfirmedLoss, string? ReviewedBy,
    DateTimeOffset? ReviewedAt, string? ReviewEvidence);
