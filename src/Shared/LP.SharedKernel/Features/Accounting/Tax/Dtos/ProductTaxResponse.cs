namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

/// <summary>A catalog product with the tax classification in force today in one set of books; unclassified when TaxCodeId is null.</summary>
public sealed record ProductTaxResponse(Guid ProductId, string Sku, string Name, string Category, bool IsActive, Guid? TaxCodeId,
    string? TaxCode, DateOnly? EffectiveFrom, string? ItemClassCode, string? ItemTypeCode, string? PackagingUnitCode,
    string? QuantityUnitCode, string? OriginCountryCode, DateOnly? NextChange, int Versions);
