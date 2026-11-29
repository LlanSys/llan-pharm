using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class ProductPack : CatalogRecord
{
    private ProductPack()
    {
    }

    [SetsRequiredMembers]
    public ProductPack(Guid productId, string name, long units, string baseUnit, string? barcode, string actor)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(baseUnit);
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(units);
        ProductId = productId;
        Name = name.Trim();
        UnitsPerPack = units;
        BaseUnit = baseUnit.Trim().ToLowerInvariant();
        Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim().ToUpperInvariant();
        CreatedBy = actor;
    }

    public Guid ProductId { get; private set; }
    public string Name { get; private set; } = "";
    public long UnitsPerPack { get; private set; }
    public string BaseUnit { get; private set; } = "";
    public string? Barcode { get; private set; }

    public bool TryConvert(long packs, out long quantity)
    {
        quantity = 0;

        if (packs <= 0 || UnitsPerPack <= 0 || packs > long.MaxValue / UnitsPerPack)
        {
            return false;
        }

        quantity = packs * UnitsPerPack;
        return true;
    }
}
