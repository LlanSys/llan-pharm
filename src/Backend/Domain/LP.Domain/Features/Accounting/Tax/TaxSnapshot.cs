using LP.Domain.Features.Accounting.Tax.Enums;

namespace LP.Domain.Features.Accounting.Tax;

/// <summary>
/// The tax applied to one posted line, copied when it posted: a later rate or code change never rewrites it. Amounts are
/// positive; the side of the line gives the sign (an output line on the debit side, such as a credit note, reduces output tax).
/// TaxInclusive says the tax was taken out of a price that included it, rather than added to a net amount.
/// </summary>
public sealed record TaxSnapshot(Guid TaxCodeId, string Code, TaxDirection Direction, decimal RatePercent, TaxRounding Rounding,
    decimal TaxableAmount, decimal TaxAmount, bool Recoverable, Guid? ProductId, bool TaxInclusive = false)
{
    /// <summary>+1 when the line adds to its direction's tax, -1 when it takes tax back.</summary>
    public static int Sign(TaxDirection direction, decimal debit, decimal credit)
    {
        return direction == TaxDirection.Output ? (credit > 0 ? 1 : -1) : (debit > 0 ? 1 : -1);
    }
}
