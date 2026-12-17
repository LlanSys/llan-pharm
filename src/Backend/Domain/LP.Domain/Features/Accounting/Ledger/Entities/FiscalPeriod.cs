using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

public sealed class FiscalPeriod : BaseEntity
{
    public const int AdjustmentNumber = 13;

    private FiscalPeriod()
    {
    }

    [SetsRequiredMembers]
    public FiscalPeriod(Guid bookId, Guid fiscalYearId, int year, int number, DateOnly startDate, DateOnly endDate, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        FiscalYearId = fiscalYearId;
        Year = year;
        Number = number;
        StartDate = startDate;
        EndDate = endDate;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid FiscalYearId { get; private set; }
    public int Year { get; private set; }
    public int Number { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public PeriodStatus Status { get; private set; } = PeriodStatus.Open;
    public DateTimeOffset? ClosedAt { get; private set; }
    public string? ClosedBy { get; private set; }
    public DateTimeOffset? ReopenedAt { get; private set; }
    public string? ReopenedBy { get; private set; }
    public string? ReopenReason { get; private set; }

    public bool IsAdjustment => Number == AdjustmentNumber;
    public bool IsOpen => Status == PeriodStatus.Open;

    public bool Contains(DateOnly date)
    {
        return !IsAdjustment && date >= StartDate && date <= EndDate;
    }

    public bool Close(string actor, DateTimeOffset now)
    {
        if (Status != PeriodStatus.Open)
        {
            return false;
        }

        Status = PeriodStatus.Closed;
        ClosedAt = now;
        ClosedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }

    /// <summary>The year-end close locks every period of its year for good. A locked period never opens again.</summary>
    public bool Lock(string actor, DateTimeOffset now)
    {
        if (Status == PeriodStatus.Locked)
        {
            return false;
        }

        Status = PeriodStatus.Locked;
        ClosedAt ??= now;
        ClosedBy ??= actor;
        SetUpdatedInfo(actor, now);
        return true;
    }

    public bool Reopen(string actor, string reason, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reason);

        if (Status != PeriodStatus.Closed || string.IsNullOrWhiteSpace(reason))
        {
            return false;
        }

        Status = PeriodStatus.Open;
        ReopenedAt = now;
        ReopenedBy = actor;
        ReopenReason = reason.Trim();
        SetUpdatedInfo(actor, now);
        return true;
    }
}
