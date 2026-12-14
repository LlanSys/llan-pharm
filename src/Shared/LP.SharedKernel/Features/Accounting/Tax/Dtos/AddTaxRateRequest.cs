namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record AddTaxRateRequest(DateOnly EffectiveFrom, decimal RatePercent, string Rounding);
