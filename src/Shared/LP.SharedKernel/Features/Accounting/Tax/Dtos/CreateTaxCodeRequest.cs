namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record CreateTaxCodeRequest(Guid BookId, string Code, string Name, string Treatment, bool InputRecoverable,
    string? KraTaxType, DateOnly EffectiveFrom, decimal RatePercent, string Rounding);
