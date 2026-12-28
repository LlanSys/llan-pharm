using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// The tax a source applied to one line: the code, the rate it used, the taxable amount and the rounded tax. The ledger checks
/// the rate against the code's rate in force on the transaction date, recomputes the tax, and, when a product is named, checks
/// the product's classification on that date. An unclassified product is refused.
/// Set TaxInclusive when the tax was taken out of a price that included it; the ledger then checks it against the full price.
/// </summary>
public sealed record PostingTax(TaxDirection Direction, Guid TaxCodeId, decimal RatePercent, decimal TaxableAmount, decimal TaxAmount,
    Guid? ProductId = null, bool TaxInclusive = false);
