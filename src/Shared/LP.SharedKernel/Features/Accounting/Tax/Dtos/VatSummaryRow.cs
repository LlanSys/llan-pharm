namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

/// <summary>Taxed lines of one code, direction and rate in a period. Amounts are net of credit notes.</summary>
public sealed record VatSummaryRow(string TaxCode, string Direction, decimal RatePercent, bool Recoverable, decimal TaxableAmount,
    decimal TaxAmount, int Lines);
