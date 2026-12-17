using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Assets.Entities;

/// <summary>What one run charged to one asset. The journal holds only the totals of each branch.</summary>
public sealed class DepreciationCharge : BaseEntity
{
    private DepreciationCharge()
    {
    }

    [SetsRequiredMembers]
    public DepreciationCharge(Guid bookId, Guid runId, Guid assetId, DateOnly month, decimal amount, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        RunId = runId;
        AssetId = assetId;
        Month = StraightLine.MonthOf(month);
        Amount = amount;
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }
    public Guid RunId
    {
        get; private set;
    }
    public Guid AssetId
    {
        get; private set;
    }
    public DateOnly Month
    {
        get; private set;
    }
    public decimal Amount
    {
        get; private set;
    }
}
