using System.Text.Json.Serialization;

namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// One line of a sale or return. Amounts are positive for both. The tax code's treatment chooses the sales account for medicines;
/// other goods go to non-medicine sales. StockQuantity is what left stock (or went back on the shelf for a return) in base units:
/// zero for a service, and for returned goods that cannot be sold again. Leave patient details out of the description.
/// TaxInclusive marks a line priced with tax: its tax was taken out of the full price. It is written only when set, so a sale
/// recorded before it existed still matches its replay.
/// </summary>
public sealed record SaleLine(string Description, bool IsMedicine, decimal NetAmount, Guid TaxCodeId, decimal TaxRatePercent, decimal TaxAmount,
    Guid? ProductId = null, long StockQuantity = 0, string? BaseUnit = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool TaxInclusive = false);
