using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockTransferLine : BaseEntity
{
    private StockTransferLine()
    {
    }

    [SetsRequiredMembers]
    public StockTransferLine(Guid transferId, Guid batchId, long quantity, string productSnapshot, string unit, string actor)
    {
        ArgumentNullException.ThrowIfNull(productSnapshot);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(actor);
        TransferId = transferId;
        BatchId = batchId;
        Quantity = quantity;
        ProductSnapshot = productSnapshot;
        BaseUnit = unit;
        CreatedBy = actor;
    }

    public Guid TransferId { get; private set; }
    public Guid BatchId { get; private set; }
    public long Quantity { get; private set; }
    public long Received { get; private set; }
    public string ProductSnapshot { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";

    public bool Receive(long quantity)
    {
        if (quantity <= 0 || quantity > Quantity - Received)
        {
            return false;
        }

        Received += quantity;
        return true;
    }
}
