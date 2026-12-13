using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Stock.Entities;

/// <summary>
/// The valuation subledger row of one product for one legal owner (FIN-02): quantity held (branches and in transit),
/// value and moving average. Separate from FEFO, which only decides which batch is picked.
/// </summary>
public sealed class ProductValuation : BaseEntity
{
    private ProductValuation()
    {
    }

    [SetsRequiredMembers]
    public ProductValuation(Guid legalOwnerId, Guid productId, string product, string baseUnit, string actor)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(baseUnit);
        ArgumentNullException.ThrowIfNull(actor);
        LegalOwnerId = legalOwnerId;
        ProductId = productId;
        Product = product;
        BaseUnit = baseUnit;
        CreatedBy = actor;
    }

    public Guid LegalOwnerId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Product { get; private set; } = "";
    public string BaseUnit { get; private set; } = "";
    public long Quantity { get; private set; }
    public decimal Value { get; private set; }
    public decimal? AverageCost { get; private set; }

    public ValuationState State => new(Quantity, Value, AverageCost);

    public void Apply(ValuationState state, string product, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (state.Quantity < 0 || state.Value < 0)
        {
            throw new InvalidOperationException("A valuation cannot go negative.");
        }

        Quantity = state.Quantity;
        Value = state.Value;
        AverageCost = state.AverageCost;
        Product = product.Length <= 300 ? product : product[..300];
        SetUpdatedInfo(actor, now);
    }
}
