namespace LP.Domain.Features.Operations.Contracts;

/// <param name="OperationId">The Operations operation that committed the occurrence; unique per occurrence kind.</param>
/// <param name="BusinessDate">The occurrence date in its branch's time zone: the transaction date of its journal.</param>
/// <param name="ReasonCode">The adjustment reason code of a stock adjustment; null otherwise.</param>
/// <param name="TransferId">The transfer an issue, receipt or confirmed transit loss belongs to.</param>
public sealed record StockOccurrence(Guid OperationId, string Kind, Guid LegalOwnerId, DateTimeOffset RecordedAt,
    DateOnly BusinessDate, string Reference, string? ReasonCode, Guid? TransferId, Guid? FromBranchId, Guid? ToBranchId,
    IReadOnlyList<StockOccurrenceLine> Lines);
