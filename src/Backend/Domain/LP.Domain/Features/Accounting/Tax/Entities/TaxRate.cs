using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Tax.Entities;

/// <summary>
/// The rate and rounding of a tax code from one date onwards. A rate row is never edited: a change is a new row with a
/// later date, so lines posted earlier keep the rate they were taxed at.
/// </summary>
public sealed class TaxRate : BaseEntity
{
    private TaxRate()
    {
    }

    [SetsRequiredMembers]
    public TaxRate(Guid bookId, Guid taxCodeId, DateOnly effectiveFrom, decimal ratePercent, TaxRounding rounding, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        TaxCodeId = taxCodeId;
        EffectiveFrom = effectiveFrom;
        RatePercent = ratePercent;
        Rounding = rounding;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid TaxCodeId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public decimal RatePercent { get; private set; }
    public TaxRounding Rounding { get; private set; }

    /// <summary>Rates take at most four decimal places, from 0 to 100 percent.</summary>
    public static bool IsValidRate(decimal ratePercent)
    {
        return ratePercent is >= 0 and <= 100 && decimal.Round(ratePercent, 4) == ratePercent;
    }

    /// <summary>The tax on a taxable amount, rounded to two decimal places by the given rule.</summary>
    public static decimal Compute(decimal taxableAmount, decimal ratePercent, TaxRounding rounding)
    {
        return Round(taxableAmount * ratePercent / 100m, rounding);
    }

    /// <summary>
    /// The tax inside an amount that already includes it. The taxable amount is what is left, so the two always add back to the
    /// amount. Adding tax to a net amount cannot reach every price: no net amount gives 70.00 at 16 percent.
    /// </summary>
    public static decimal ComputeInclusive(decimal amountWithTax, decimal ratePercent, TaxRounding rounding)
    {
        return Round(amountWithTax * ratePercent / (100m + ratePercent), rounding);
    }

    public decimal Compute(decimal taxableAmount)
    {
        return Compute(taxableAmount, RatePercent, Rounding);
    }

    /// <summary>Whether a line's tax follows this rate, by the rule for prices entered with or without tax.</summary>
    public bool Matches(decimal taxableAmount, decimal taxAmount, bool taxInclusive)
    {
        return taxAmount == (taxInclusive
            ? ComputeInclusive(taxableAmount + taxAmount, RatePercent, Rounding)
            : Compute(taxableAmount));
    }

    /// <summary>The row in force on a date: the latest one that starts on or before it.</summary>
    public static TaxRate? InForce(IEnumerable<TaxRate> rates, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(rates);
        return rates.Where(rate => rate.EffectiveFrom <= date).MaxBy(rate => rate.EffectiveFrom);
    }

    private static decimal Round(decimal amount, TaxRounding rounding)
    {
        return decimal.Round(amount, 2, rounding == TaxRounding.HalfEven ? MidpointRounding.ToEven : MidpointRounding.AwayFromZero);
    }
}
