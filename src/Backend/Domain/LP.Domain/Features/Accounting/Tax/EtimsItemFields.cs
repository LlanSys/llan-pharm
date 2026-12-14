namespace LP.Domain.Features.Accounting.Tax;

/// <summary>
/// The item fields an eTIMS invoice line carries for a product. Stored now so the later fiscal integration has them; their
/// code lists come from the eTIMS specification and are reviewed by the tax owner.
/// </summary>
public sealed record EtimsItemFields(string? ItemClassCode, string? ItemTypeCode, string? PackagingUnitCode, string? QuantityUnitCode,
    string? OriginCountryCode);
