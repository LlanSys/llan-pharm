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
    public CatalogProduct Product { get; private set; } = null!;
    public string Name { get; private set; } = "";
    public long UnitsPerPack { get; private set; }
    public string BaseUnit { get; private set; } = "";
    public string? Barcode { get; private set; }
    public int Version { get; private set; } = 1;
    public Guid? SeriesRootId { get; private set; }
    public ProductPack? SeriesRoot { get; private set; }
    public Guid? ReplacesId { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public string? EndedBy { get; private set; }

    public ProductPack CreateSuccessor(string name, long units, string actor)
    {
        if (EndedAt.HasValue || IsDeleted)
        {
            throw new InvalidOperationException("Only a current pack can be revised.");
        }

        return new ProductPack(ProductId, name, units, BaseUnit, null, actor)
        {
            TenantId = TenantId,
            SeriesRootId = SeriesRootId ?? Id,
            ReplacesId = Id,
            Version = checked(Version + 1)
        };
    }

    public bool TryEnd(string actor, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        if (EndedAt.HasValue || IsDeleted)
        {
            return false;
        }

        EndedAt = now;
        EndedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }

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
