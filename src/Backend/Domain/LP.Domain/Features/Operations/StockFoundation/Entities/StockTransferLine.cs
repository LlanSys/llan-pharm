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

    public Guid TransferId
    {
        get; private set;
    }
    public Guid BatchId
    {
        get; private set;
    }
    public long Quantity
    {
        get; private set;
    }
    public long? Dispatched
    {
        get; private set;
    }
    public long Received
    {
        get; private set;
    }
    public long Disputed
    {
        get; private set;
    }
    public long Lost
    {
        get; private set;
    }
    public long Receivable => (Dispatched ?? Quantity) - Received - Lost - Disputed;
    public string ProductSnapshot { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";

    internal void Dispatch(long quantity)
    {
        Dispatched = quantity;
    }

    public bool ReportShortage(long quantity)
    {
        if (quantity <= 0 || quantity > Receivable)
        {
            return false;
        }

        Disputed += quantity;
        return true;
    }

    public bool ResolveShortage(long quantity, bool confirmLoss)
    {
        if (quantity <= 0 || quantity > Disputed)
        {
            return false;
        }

        Disputed -= quantity;

        if (confirmLoss)
        {
            Lost += quantity;
        }

        return true;
    }

    public bool Receive(long quantity)
    {
        if (quantity <= 0 || quantity > Receivable)
        {
            return false;
        }

        Received += quantity;
        return true;
    }
}
