using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Stock.Entities;

/// <summary>One branch and product of a stock occurrence, as Operations committed it.</summary>
public sealed class StockPostingLine : BaseEntity
{
    private StockPostingLine()
    {
    }

    [SetsRequiredMembers]
    internal StockPostingLine(Guid itemId, int lineNumber, Guid branchId, Guid productId, string product, string baseUnit, long delta,
        decimal? unitCost, string? reasonCode, string actor)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(baseUnit);
        ArgumentNullException.ThrowIfNull(actor);
        ItemId = itemId;
        LineNumber = lineNumber;
        BranchId = branchId;
        ProductId = productId;
        Product = product.Length <= 300 ? product : product[..300];
        BaseUnit = baseUnit;
        Delta = delta;
        UnitCost = unitCost;
        ReasonCode = reasonCode;
        CreatedBy = actor;
    }

    public Guid ItemId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Product { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";

    /// <summary>Base units added (positive) or removed (negative) at the branch.</summary>
    public long Delta { get; private set; }

    /// <summary>The source's unit cost (opening stock and receipts).</summary>
    public decimal? UnitCost { get; private set; }

    public string? ReasonCode { get; private set; }

    /// <summary>A unit cost a person entered because the product had none. Used only when the source has no cost.</summary>
    public decimal? SuppliedUnitCost { get; private set; }

    public string? SuppliedBy { get; private set; }
    public DateTimeOffset? SuppliedAt { get; private set; }

    public decimal? EffectiveUnitCost => UnitCost ?? SuppliedUnitCost;

    internal void Supply(decimal unitCost, string actor, DateTimeOffset now)
    {
        SuppliedUnitCost = unitCost;
        SuppliedBy = actor;
        SuppliedAt = now;
        SetUpdatedInfo(actor, now);
    }
}
