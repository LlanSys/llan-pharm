namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

/// <summary>The tax a line would carry: the code and rate in force on the date and the rounded tax.</summary>
public sealed record TaxQuoteResponse(Guid TaxCodeId, string Code, string Treatment, decimal RatePercent, string Rounding,
    decimal TaxableAmount, decimal TaxAmount, bool Recoverable);
