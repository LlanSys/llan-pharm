using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class StockDocumentLine : BaseEntity
{
    private StockDocumentLine()
    {
    }

    [SetsRequiredMembers]
    public StockDocumentLine(Guid documentId, Guid batchId, long delta, long? expected, long entered, long factor, decimal unitCost, string productSnapshot, string unit, string actor, Guid? packId = null)
    {
        ArgumentNullException.ThrowIfNull(productSnapshot);
        ArgumentNullException.ThrowIfNull(unit);
        ArgumentNullException.ThrowIfNull(actor);
        DocumentId = documentId;
        BatchId = batchId;
        Delta = delta;
        ExpectedQuantity = expected;
        EnteredQuantity = entered;
        PackFactor = factor;
        PackId = packId;
        BaseUnitCost = unitCost;
        ProductSnapshot = productSnapshot;
        BaseUnit = unit;
        CreatedBy = actor;
    }

    public Guid DocumentId { get; private set; }
    public Guid BatchId { get; private set; }
    public long Delta { get; private set; }
    public long? ExpectedQuantity { get; private set; }
    public long EnteredQuantity { get; private set; }
    public long PackFactor { get; private set; }
    public Guid? PackId { get; private set; }
    public ProductPack? Pack { get; private set; }
    public decimal BaseUnitCost { get; private set; }
    public string ProductSnapshot { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";
}
