namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

public sealed record TaxCodeResponse(Guid Id, Guid BookId, string Code, string Name, string Treatment, bool InputRecoverable,
    bool IsActive, string? KraTaxType, bool KraConfirmed, string? KraConfirmedBy, DateTimeOffset? KraConfirmedAt,
    decimal? CurrentRate, IReadOnlyList<TaxRateResponse> Rates);
