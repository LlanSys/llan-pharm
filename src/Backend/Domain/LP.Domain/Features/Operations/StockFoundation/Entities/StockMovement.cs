using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockMovement : BaseEntity
{
    private StockMovement()
    {
    }

    [SetsRequiredMembers]
    public StockMovement(Guid operationId, Guid ownerId, Guid locationId, Guid batchId, long delta, string productSnapshot, string unit, decimal? unitCost, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(productSnapshot);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(actor);
        OperationId = operationId;
        LegalOwnerId = ownerId;
        LocationId = locationId;
        BatchId = batchId;
        Delta = delta;
        ProductSnapshot = productSnapshot;
        BaseUnit = unit;
        BaseUnitCost = unitCost;
        CreatedBy = actor;
        OccurredAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid LegalOwnerId { get; private set; }
    public Guid LocationId { get; private set; }
    public Guid BatchId { get; private set; }
    public long Delta { get; private set; }
    public string ProductSnapshot { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";
    public decimal? BaseUnitCost { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
