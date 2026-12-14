namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record SetProductTaxRequest(Guid BookId, Guid ProductId, Guid TaxCodeId, DateOnly EffectiveFrom, string? ItemClassCode,
    string? ItemTypeCode, string? PackagingUnitCode, string? QuantityUnitCode, string? OriginCountryCode);
