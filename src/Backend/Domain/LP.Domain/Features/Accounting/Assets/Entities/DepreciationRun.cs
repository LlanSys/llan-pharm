using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Assets.Entities;

/// <summary>
/// One posted depreciation journal for a month. A month normally has one; an asset registered after it ran, while the month is still
/// open, adds another.
/// </summary>
public sealed class DepreciationRun : BaseEntity
{
    private DepreciationRun()
    {
    }

    [SetsRequiredMembers]
    public DepreciationRun(Guid bookId, DateOnly month, int number, Guid journalId, decimal total, int assetCount, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Month = StraightLine.MonthOf(month);
        Number = number;
        JournalId = journalId;
        Total = total;
        AssetCount = assetCount;
        RunAt = now;
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }

    /// <summary>The month charged, as its first day.</summary>
    public DateOnly Month
    {
        get; private set;
    }

    /// <summary>1 for the month's first run.</summary>
    public int Number
    {
        get; private set;
    }
    public Guid JournalId
    {
        get; private set;
    }
    public decimal Total
    {
        get; private set;
    }
    public int AssetCount
    {
        get; private set;
    }
    public DateTimeOffset RunAt
    {
        get; private set;
    }
}
