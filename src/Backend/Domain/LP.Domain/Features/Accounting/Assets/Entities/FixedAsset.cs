using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Assets.Entities;

/// <summary>
/// One asset on the register. Its cost is already in the ledger through a supplier bill, a cash payment or an opening balance, so
/// registering it posts nothing. One person prepares it and another approves it; from then on its figures do not change and it
/// depreciates until it is disposed of.
/// </summary>
public sealed class FixedAsset : BaseEntity
{
    private FixedAsset()
    {
    }

    [SetsRequiredMembers]
    public FixedAsset(Guid bookId, AssetCategory category, Guid branchId, string code, AssetDetails details, string actor)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(actor);

        if (Problem(details) is { } problem)
        {
            throw new ArgumentException(problem, nameof(details));
        }

        BookId = bookId;
        CategoryId = category.Id;
        AssetAccountId = category.AssetAccountId;
        BranchId = branchId;
        Code = code.Trim().ToUpperInvariant();
        Name = details.Name.Trim();
        SerialNumber = Given(details.SerialNumber);
        Reference = Given(details.Reference);
        AcquisitionDate = details.AcquisitionDate;
        InServiceDate = details.InServiceDate;
        Cost = details.Cost;
        ResidualValue = details.ResidualValue;
        UsefulLifeMonths = details.UsefulLifeMonths;
        OpeningDepreciation = details.OpeningDepreciation;
        OpeningThrough = details.OpeningThrough;
        AccumulatedDepreciation = details.OpeningDepreciation;
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }
    public Guid CategoryId
    {
        get; private set;
    }

    /// <summary>The account that holds the cost, taken from the category.</summary>
    public Guid AssetAccountId
    {
        get; private set;
    }
    public Guid BranchId
    {
        get; private set;
    }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string? SerialNumber
    {
        get; private set;
    }

    /// <summary>The supplier bill or other document that brought the cost into the ledger.</summary>
    public string? Reference
    {
        get; private set;
    }
    public DateOnly AcquisitionDate
    {
        get; private set;
    }

    /// <summary>The day it was ready for use. Its month carries the first charge.</summary>
    public DateOnly InServiceDate
    {
        get; private set;
    }
    public decimal Cost
    {
        get; private set;
    }
    public decimal ResidualValue
    {
        get; private set;
    }

    /// <summary>The whole life from the month in service, including months depreciated before these books.</summary>
    public int UsefulLifeMonths
    {
        get; private set;
    }

    /// <summary>Depreciation from earlier records, already in the ledger through the opening balances.</summary>
    public decimal OpeningDepreciation
    {
        get; private set;
    }

    /// <summary>The month end the opening depreciation reaches.</summary>
    public DateOnly? OpeningThrough
    {
        get; private set;
    }
    public decimal AccumulatedDepreciation
    {
        get; private set;
    }

    /// <summary>The last month a depreciation run charged, as its first day.</summary>
    public DateOnly? LastChargedMonth
    {
        get; private set;
    }
    public AssetStatus Status { get; private set; } = AssetStatus.Draft;
    public string? ApprovedBy
    {
        get; private set;
    }
    public DateTimeOffset? ApprovedAt
    {
        get; private set;
    }
    public string? DiscardedBy
    {
        get; private set;
    }
    public DateTimeOffset? DiscardedAt
    {
        get; private set;
    }
    public DateOnly? DisposalDate
    {
        get; private set;
    }

    public decimal CarryingAmount => Cost - AccumulatedDepreciation;

    /// <summary>The first month these books charge, as its first day.</summary>
    public DateOnly FirstMonth => FirstMonthOf(InServiceDate, OpeningThrough);

    /// <summary>Why the figures cannot make an asset, or null.</summary>
    public static string? Problem(AssetDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);

        if (details.Cost <= 0m)
        {
            return "Enter the cost of the asset.";
        }

        if (details.ResidualValue < 0m || details.ResidualValue > details.Cost)
        {
            return "The residual value is between zero and the cost.";
        }

        if (details.UsefulLifeMonths is < 1 or > StraightLine.MaxLifeMonths)
        {
            return $"The useful life is between 1 and {StraightLine.MaxLifeMonths} months.";
        }

        if (details.InServiceDate < details.AcquisitionDate)
        {
            return "An asset cannot be in use before it was acquired.";
        }

        if (details.OpeningDepreciation < 0m || details.OpeningDepreciation > details.Cost - details.ResidualValue)
        {
            return "Depreciation brought forward is between zero and the cost less the residual value.";
        }

        if (details.OpeningThrough is not { } through)
        {
            return details.OpeningDepreciation == 0m ? null : "Enter the month end the depreciation brought forward reaches.";
        }

        if (through != StraightLine.MonthEnd(through) || through < details.InServiceDate)
        {
            return "Depreciation brought forward reaches a month end on or after the day the asset was ready for use.";
        }

        return RemainingMonths(details.InServiceDate, through, details.UsefulLifeMonths) <= 0
            && details.OpeningDepreciation < details.Cost - details.ResidualValue
            ? "The useful life ended before these books start, but the asset is not fully depreciated. Enter a longer life or all of its depreciation."
            : null;
    }

    /// <summary>All depreciation from the day it was ready for use to the end of a month, whether or not it has been posted.</summary>
    public decimal DepreciationTo(DateOnly month)
    {
        var left = Cost - ResidualValue - OpeningDepreciation;
        return OpeningDepreciation + StraightLine.ChargedTo(left, RemainingMonths(InServiceDate, OpeningThrough, UsefulLifeMonths), FirstMonth, month);
    }

    /// <summary>What a run for a month still has to charge. Months missed earlier are caught up.</summary>
    public decimal DueFor(DateOnly month)
    {
        return Status == AssetStatus.Active ? Math.Max(0m, DepreciationTo(month) - AccumulatedDepreciation) : 0m;
    }

    /// <summary>Maker-checker: the person who approves differs from the person who prepared it.</summary>
    public bool CanApprove(string actor)
    {
        return Status == AssetStatus.Draft && !string.IsNullOrWhiteSpace(actor) && !string.Equals(actor, CreatedBy, StringComparison.Ordinal);
    }

    public void Approve(string actor, DateTimeOffset now)
    {
        if (!CanApprove(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be approved.");
        }

        Status = AssetStatus.Active;
        ApprovedBy = actor;
        ApprovedAt = now;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != AssetStatus.Draft)
        {
            return false;
        }

        Status = AssetStatus.Discarded;
        DiscardedBy = actor;
        DiscardedAt = now;
        SetUpdatedInfo(actor, now);
        return true;
    }

    public void Charge(DateOnly month, decimal amount, string actor, DateTimeOffset now)
    {
        if (amount <= 0m || amount != DueFor(month))
        {
            throw new InvalidOperationException("A run charges exactly what is due for the month.");
        }

        AccumulatedDepreciation += amount;
        LastChargedMonth = LastChargedMonth > month ? LastChargedMonth : month;
        SetUpdatedInfo(actor, now);
    }

    /// <summary>
    /// What leaving on a date adds to (or takes back from) the depreciation posted so far: every month before the one it leaves in
    /// is charged and that month is not.
    /// </summary>
    public decimal DisposalAdjustment(DateOnly date)
    {
        return DepreciationTo(StraightLine.MonthOf(date).AddMonths(-1)) - AccumulatedDepreciation;
    }

    /// <summary>Why the asset cannot leave on a date, or null.</summary>
    public string? DisposalProblem(DateOnly date)
    {
        if (Status != AssetStatus.Active)
        {
            return "Only an active asset can be disposed of.";
        }

        if (date < AcquisitionDate)
        {
            return "An asset cannot be disposed of before it was acquired.";
        }

        if (OpeningThrough is { } through && date <= through)
        {
            return FormattableString.Invariant($"These books hold the asset after {through:yyyy-MM-dd}. Date the disposal later.");
        }

        return LastChargedMonth is { } last && date < last
            ? FormattableString.Invariant($"Depreciation is posted to {StraightLine.MonthEnd(last):yyyy-MM-dd}. Date the disposal on or after {last:yyyy-MM-dd}.")
            : null;
    }

    public void MarkDisposed(DateOnly date, decimal adjustment, string actor, DateTimeOffset now)
    {
        if (DisposalProblem(date) is { } problem)
        {
            throw new InvalidOperationException(problem);
        }

        AccumulatedDepreciation += adjustment;
        Status = AssetStatus.Disposed;
        DisposalDate = date;
        SetUpdatedInfo(actor, now);
    }

    /// <summary>Takes a wrongly registered asset off the register. Only the opening depreciation, which these books never charged, is left.</summary>
    public void Remove(DateOnly date, string actor, DateTimeOffset now)
    {
        if (DisposalProblem(date) is { } problem)
        {
            throw new InvalidOperationException(problem);
        }

        AccumulatedDepreciation = OpeningDepreciation;
        Status = AssetStatus.Removed;
        DisposalDate = date;
        SetUpdatedInfo(actor, now);
    }

    private static DateOnly FirstMonthOf(DateOnly inService, DateOnly? openingThrough)
    {
        return openingThrough is { } through ? StraightLine.MonthOf(through).AddMonths(1) : StraightLine.MonthOf(inService);
    }

    private static int RemainingMonths(DateOnly inService, DateOnly? openingThrough, int life)
    {
        return life - StraightLine.MonthsBetween(inService, FirstMonthOf(inService, openingThrough));
    }

    private static string? Given(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
