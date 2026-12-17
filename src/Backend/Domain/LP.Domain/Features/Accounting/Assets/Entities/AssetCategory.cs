using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Assets.Entities;

/// <summary>A class of fixed assets: the account that holds its cost and the useful life suggested for a new asset.</summary>
public sealed class AssetCategory : BaseEntity
{
    private AssetCategory()
    {
    }

    [SetsRequiredMembers]
    public AssetCategory(Guid bookId, string name, Guid assetAccountId, int usefulLifeMonths, string actor)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        AssetAccountId = assetAccountId;
        CreatedBy = actor;
        Apply(name, usefulLifeMonths);
    }

    public Guid BookId
    {
        get; private set;
    }
    public string Name { get; private set; } = "";

    /// <summary>Fixed once created: assets already registered keep their cost in this account.</summary>
    public Guid AssetAccountId
    {
        get; private set;
    }
    public int UsefulLifeMonths
    {
        get; private set;
    }
    public bool IsActive { get; private set; } = true;

    /// <summary>A new life is a suggestion for later assets. It never changes one already registered.</summary>
    public void Update(string name, int usefulLifeMonths, bool isActive, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(name);
        Apply(name, usefulLifeMonths);
        IsActive = isActive;
        SetUpdatedInfo(actor, now);
    }

    private void Apply(string name, int usefulLifeMonths)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(usefulLifeMonths, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(usefulLifeMonths, StraightLine.MaxLifeMonths);
        Name = name.Trim();
        UsefulLifeMonths = usefulLifeMonths;
    }
}
