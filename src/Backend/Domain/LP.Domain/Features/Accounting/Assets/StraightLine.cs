namespace LP.Domain.Features.Accounting.Assets;

/// <summary>
/// Straight-line depreciation by whole months. The month an asset becomes available for use carries a full charge and the month it
/// leaves carries none. Each figure is the rounded total to a month, so the last month brings the total to exactly the amount.
/// </summary>
public static class StraightLine
{
    public const int MaxLifeMonths = 600;

    public static DateOnly MonthOf(DateOnly date)
    {
        return new DateOnly(date.Year, date.Month, 1);
    }

    public static DateOnly MonthEnd(DateOnly date)
    {
        return MonthOf(date).AddMonths(1).AddDays(-1);
    }

    /// <summary>Whole months from one month to another: zero for the same month.</summary>
    public static int MonthsBetween(DateOnly from, DateOnly to)
    {
        return ((to.Year - from.Year) * 12) + to.Month - from.Month;
    }

    /// <summary>The part of an amount spread over a number of months that is charged once a month has ended.</summary>
    public static decimal ChargedTo(decimal amount, int months, DateOnly firstMonth, DateOnly month)
    {
        var elapsed = MonthsBetween(firstMonth, month) + 1;

        if (elapsed <= 0 || amount <= 0m || months <= 0)
        {
            return 0m;
        }

        return elapsed >= months ? amount : decimal.Round(amount * elapsed / months, 2, MidpointRounding.AwayFromZero);
    }
}
