using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;

public sealed class StocktakeLine : BaseEntity
{
    private StocktakeLine()
    {
    }

    [SetsRequiredMembers]
    public StocktakeLine(Guid stocktakeId, StockBatch batch, CatalogProduct product, long quantity,
        long movementCount, string actor)
    {
        StocktakeId = stocktakeId;
        BatchId = batch.Id;
        Lot = batch.Lot;
        Description = product.Sku + " | " + product.Name;
        BaseUnit = product.BaseUnit;
        CreatedBy = actor;
        CutoffQuantity = quantity;
        SetCheckpoint(quantity, movementCount);
    }

    public Guid StocktakeId
    {
        get; private set;
    }
    public Guid BatchId
    {
        get; private set;
    }
    public string Lot { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";
    public long CutoffQuantity
    {
        get; private set;
    }
    public long ObservationExpected
    {
        get; private set;
    }
    public long ObservationMovementCount
    {
        get; private set;
    }
    public long? CountedQuantity
    {
        get; private set;
    }
    public string? Reason
    {
        get; private set;
    }
    public long Variance => CountedQuantity.GetValueOrDefault() - ObservationExpected;

    public void SetCheckpoint(long quantity, long movementCount)
    {
        ObservationExpected = quantity;
        ObservationMovementCount = movementCount;
    }

    public void Count(long quantity)
    {
        CountedQuantity = quantity;
    }

    public void SetVarianceReason(string code)
    {
        Reason = code;
    }
}
