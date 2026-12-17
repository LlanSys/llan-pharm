using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

public sealed class FiscalYear : BaseEntity
{
    private FiscalYear()
    {
    }

    [SetsRequiredMembers]
    public FiscalYear(Guid bookId, int year, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Year = year;
        StartDate = new DateOnly(year, 1, 1);
        EndDate = new DateOnly(year, 12, 31);
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public int Year { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public string? ClosedBy { get; private set; }

    /// <summary>The journal that moved the year's income and expenses to retained earnings; empty when there were none.</summary>
    public Guid? ClosingJournalId { get; private set; }

    public bool IsClosed => ClosedAt.HasValue;

    public bool Close(Guid? closingJournalId, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (IsClosed)
        {
            return false;
        }

        ClosedAt = now;
        ClosedBy = actor;
        ClosingJournalId = closingJournalId;
        SetUpdatedInfo(actor, now);
        return true;
    }

    /// <summary>Twelve calendar-month periods followed by period 13 for year-end and audit adjustments.</summary>
    public IReadOnlyList<FiscalPeriod> CreatePeriods(string actor)
    {
        var periods = new List<FiscalPeriod>(13);

        for (var month = 1; month <= 12; month++)
        {
            var start = new DateOnly(Year, month, 1);
            periods.Add(new FiscalPeriod(BookId, Id, Year, month, start, start.AddMonths(1).AddDays(-1), actor));
        }

        periods.Add(new FiscalPeriod(BookId, Id, Year, FiscalPeriod.AdjustmentNumber, EndDate, EndDate, actor));
        return periods;
    }
}
