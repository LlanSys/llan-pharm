using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Stock.Entities;

/// <summary>How far the ledger has read the Operations stock feed. One row per tenant; Accounting's own cursor.</summary>
public sealed class StockFeedCursor : BaseEntity
{
    private StockFeedCursor()
    {
    }

    [SetsRequiredMembers]
    public StockFeedCursor(string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        Position = DateTimeOffset.UnixEpoch;
        CreatedBy = actor;
    }

    public DateTimeOffset Position { get; private set; }

    public void Advance(DateTimeOffset position, string actor, DateTimeOffset now)
    {
        if (position > Position)
        {
            Position = position;
            SetUpdatedInfo(actor, now);
        }
    }
}
