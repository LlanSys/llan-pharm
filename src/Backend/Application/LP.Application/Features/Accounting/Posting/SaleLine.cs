namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// One line of a sale or return. Amounts are positive for both. The tax code's treatment chooses the sales account for medicines;
/// other goods go to non-medicine sales. StockQuantity is what left stock (or went back on the shelf for a return) in base units:
/// zero for a service, and for returned goods that cannot be sold again. Leave patient details out of the description.
/// </summary>
public sealed record SaleLine(string Description, bool IsMedicine, decimal NetAmount, Guid TaxCodeId, decimal TaxRatePercent, decimal TaxAmount,
    Guid? ProductId = null, long StockQuantity = 0, string? BaseUnit = null);
