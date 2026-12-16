namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// Money a payment provider paid out, as the payments module (M11) hands it to the ledger. NetAmount is what reached the registered
/// cash account; it must equal the gross less the fees, so a fee is never mistaken for missing money (AT-PAY-10).
/// </summary>
public sealed record SettlementPosting(Guid LegalOwnerId, string SettlementKey, string Reference, SettlementProvider Provider, Guid CashAccountId,
    DateOnly TransactionDate, DateTimeOffset RecordedAt, decimal NetAmount, IReadOnlyList<SettlementLine> Lines);
