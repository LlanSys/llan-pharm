using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockBalance : BaseEntity
{
    private StockBalance()
    {
    }

    [SetsRequiredMembers]
    public StockBalance(Guid locationId, Guid batchId, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        LocationId = locationId;
        BatchId = batchId;
        CreatedBy = actor;
    }

    public Guid LocationId { get; private set; }
    public Guid BatchId { get; private set; }
    public long Quantity { get; private set; }

    public bool CanApply(long delta)
    {
        return delta >= 0 ? Quantity <= long.MaxValue - delta : delta != long.MinValue && Quantity >= -delta;
    }

    public bool Apply(long delta)
    {
        if (!CanApply(delta))
        {
            return false;
        }

        Quantity += delta;
        return true;
    }
}
