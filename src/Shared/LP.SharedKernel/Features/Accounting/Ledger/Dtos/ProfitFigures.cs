namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>The four columns of a profit and loss line.</summary>
public sealed record ProfitFigures(decimal Period, decimal PreviousPeriod, decimal YearToDate, decimal PreviousYearToDate)
{
    public static readonly ProfitFigures Zero = new(0m, 0m, 0m, 0m);

    public bool IsZero => this == Zero;

    public static ProfitFigures operator +(ProfitFigures left, ProfitFigures right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new ProfitFigures(left.Period + right.Period, left.PreviousPeriod + right.PreviousPeriod, left.YearToDate + right.YearToDate,
            left.PreviousYearToDate + right.PreviousYearToDate);
    }

    public static ProfitFigures operator -(ProfitFigures left, ProfitFigures right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new ProfitFigures(left.Period - right.Period, left.PreviousPeriod - right.PreviousPeriod, left.YearToDate - right.YearToDate,
            left.PreviousYearToDate - right.PreviousYearToDate);
    }

    public static ProfitFigures Add(ProfitFigures left, ProfitFigures right)
    {
        return left + right;
    }

    public static ProfitFigures Subtract(ProfitFigures left, ProfitFigures right)
    {
        return left - right;
    }
}
