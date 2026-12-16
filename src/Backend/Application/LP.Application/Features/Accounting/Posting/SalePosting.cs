namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// A completed sale, or a return when ReturnOfSaleKey names the sale it corrects, as the sales module (M10) hands it to the ledger.
/// SaleKey identifies the occurrence: sending the same content again posts nothing new, and different content is refused.
/// Reference is the printed receipt, invoice or credit note number. The tenders and charges add up to the lines with tax.
/// </summary>
public sealed record SalePosting(Guid LegalOwnerId, Guid BranchId, string SaleKey, string Reference, DateOnly TransactionDate,
    DateTimeOffset RecordedAt, IReadOnlyList<SaleLine> Lines, IReadOnlyList<SaleTender> Tenders, IReadOnlyList<SaleCharge> Charges,
    string? ReturnOfSaleKey = null);
