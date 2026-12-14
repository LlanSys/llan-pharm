using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Application.Features.Accounting.Tax;

/// <summary>
/// The Kenya VAT codes offered when a set of books is set up. The tax owner reviews them before live use. The eTIMS tax types
/// are the commonly cited letters and stay unconfirmed until the tax owner checks them against the eTIMS specification.
/// </summary>
public static class KenyaTaxTemplate
{
    /// <summary>The standard rate returned to 16 percent on 1 January 2021; the template's rates start then.</summary>
    public static readonly DateOnly EffectiveFrom = new(2021, 1, 1);

    public static IReadOnlyList<TaxTemplateCode> Codes { get; } =
    [
        new("VAT16", "Standard rate 16%", TaxTreatment.Standard, true, "B", 16m),
        new("VAT0", "Zero-rated", TaxTreatment.ZeroRated, true, "C", 0m),
        new("EXEMPT", "Exempt", TaxTreatment.Exempt, false, "A", 0m),
        new("NONVAT", "Outside the scope of VAT", TaxTreatment.OutOfScope, false, "D", 0m)
    ];
}
