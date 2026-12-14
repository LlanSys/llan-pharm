using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Stock.Entities;

/// <summary>
/// Stock of one product issued on a transfer and not yet received or written off, at the value it left the sending
/// branch. Receipts and confirmed losses clear it at that value, so moving stock between branches never changes cost.
/// </summary>
public sealed class StockTransitLot : BaseEntity
{
    private StockTransitLot()
    {
    }

    [SetsRequiredMembers]
    public StockTransitLot(Guid legalOwnerId, Guid transferId, Guid productId, Guid fromBranchId, Guid toBranchId, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        LegalOwnerId = legalOwnerId;
        TransferId = transferId;
        ProductId = productId;
        FromBranchId = fromBranchId;
        ToBranchId = toBranchId;
        CreatedBy = actor;
    }

    public Guid LegalOwnerId { get; private set; }
    public Guid TransferId { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid FromBranchId { get; private set; }
    public Guid ToBranchId { get; private set; }
    public long Quantity { get; private set; }
    public decimal Value { get; private set; }

    public void Issue(long quantity, decimal value, string actor, DateTimeOffset now)
    {
        if (quantity <= 0 || value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Only stock that left a branch can be in transit.");
        }

        Quantity = checked(Quantity + quantity);
        Value += value;
        SetUpdatedInfo(actor, now);
    }

    /// <summary>The value of part of the lot: the whole remaining value when the last unit leaves it.</summary>
    public decimal? ValueOf(long quantity)
    {
        if (quantity <= 0 || quantity > Quantity)
        {
            return null;
        }

        return quantity == Quantity ? Value : Math.Min(Value, decimal.Round(Value * quantity / Quantity, 2, MidpointRounding.AwayFromZero));
    }

    public void Clear(long quantity, decimal value, string actor, DateTimeOffset now)
    {
        if (quantity <= 0 || quantity > Quantity || value > Value)
        {
            throw new InvalidOperationException("More stock cannot leave transit than was issued.");
        }

        Quantity -= quantity;
        Value = Quantity == 0 ? 0m : Value - value;
        SetUpdatedInfo(actor, now);
    }
}
