namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record TaxRateResponse(Guid Id, DateOnly EffectiveFrom, decimal RatePercent, string Rounding, string CreatedBy,
    DateTimeOffset CreatedAt);
