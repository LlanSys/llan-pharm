namespace LP.Domain.Features.Accounting.Tax.Enums;

/// <summary>How a supply under a tax code is treated for VAT.</summary>
public enum TaxTreatment
{
    /// <summary>Taxable at a positive rate.</summary>
    Standard,

    /// <summary>Taxable at zero percent; input VAT on related purchases stays recoverable.</summary>
    ZeroRated,

    /// <summary>Not taxable; input VAT on related purchases is not recoverable.</summary>
    Exempt,

    /// <summary>Outside the VAT system (for example a non-VAT charge).</summary>
    OutOfScope
}
