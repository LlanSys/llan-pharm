using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Tax.Entities;

/// <summary>
/// The tax code of a catalog product in one set of books from a date onwards, with the item fields eTIMS needs. Rows are
/// never edited: a reclassification is a new row with a later date. A product with no row in force cannot be taxed.
/// </summary>
public sealed class ProductTaxClass : BaseEntity
{
    private ProductTaxClass()
    {
    }

    [SetsRequiredMembers]
    public ProductTaxClass(Guid bookId, Guid productId, string product, Guid taxCodeId, DateOnly effectiveFrom, EtimsItemFields item,
        string actor)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        ProductId = productId;
        Product = product.Trim();
        TaxCodeId = taxCodeId;
        EffectiveFrom = effectiveFrom;
        ItemClassCode = Clean(item.ItemClassCode);
        ItemTypeCode = Clean(item.ItemTypeCode);
        PackagingUnitCode = Clean(item.PackagingUnitCode);
        QuantityUnitCode = Clean(item.QuantityUnitCode);
        OriginCountryCode = Clean(item.OriginCountryCode);
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid ProductId { get; private set; }

    /// <summary>The product's SKU and name when it was classified.</summary>
    public string Product { get; private set; } = "";

    public Guid TaxCodeId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }

    /// <summary>eTIMS item classification code.</summary>
    public string? ItemClassCode { get; private set; }

    /// <summary>eTIMS item type (raw material, finished product or service).</summary>
    public string? ItemTypeCode { get; private set; }

    public string? PackagingUnitCode { get; private set; }
    public string? QuantityUnitCode { get; private set; }
    public string? OriginCountryCode { get; private set; }

    public EtimsItemFields Item => new(ItemClassCode, ItemTypeCode, PackagingUnitCode, QuantityUnitCode, OriginCountryCode);

    /// <summary>The row in force on a date: the latest one that starts on or before it.</summary>
    public static ProductTaxClass? InForce(IEnumerable<ProductTaxClass> rows, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return rows.Where(row => row.EffectiveFrom <= date).MaxBy(row => row.EffectiveFrom);
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    }
}
