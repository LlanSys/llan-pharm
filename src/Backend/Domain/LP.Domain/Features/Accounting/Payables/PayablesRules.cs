using System.Text.RegularExpressions;

namespace LP.Domain.Features.Accounting.Payables;

public static partial class PayablesRules
{
    public const int MaxTermsDays = 365;

    /// <summary>A KRA PIN is a letter, nine digits and a letter, for example P051234567X.</summary>
    public static bool IsKraPin(string? value)
    {
        return value is not null && KraPinPattern().IsMatch(value);
    }

    /// <summary>The ageing bucket of an open amount on a date: 0 not yet due, then 1-30, 31-60, 61-90 and over 90 days past due.</summary>
    public static int AgeingBucket(DateOnly dueDate, DateOnly asAt)
    {
        var overdue = asAt.DayNumber - dueDate.DayNumber;
        return overdue switch
        {
            <= 0 => 0,
            <= 30 => 1,
            <= 60 => 2,
            <= 90 => 3,
            _ => 4
        };
    }

    [GeneratedRegex("^[A-Z][0-9]{9}[A-Z]$", RegexOptions.CultureInvariant)]
    private static partial Regex KraPinPattern();
}
