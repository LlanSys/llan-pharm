namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

/// <summary>
/// The VAT of one period: taxed lines by code, adjustments, and the VAT control accounts' movement reconciled to them
/// (a difference other than zero needs investigation). Balances are at the period end, before any settlement of it.
/// </summary>
public sealed record VatSummaryResponse(Guid BookId, Guid PeriodId, int Year, int PeriodNumber, DateOnly StartDate, DateOnly EndDate,
    IReadOnlyList<VatSummaryRow> Rows, decimal OutputTax, decimal InputTaxRecoverable, decimal InputTaxNotRecoverable,
    decimal OutputAdjustments, decimal InputAdjustments, decimal OutputMovement, decimal InputMovement, decimal OutputDifference,
    decimal InputDifference, decimal OutputBalance, decimal InputBalance, decimal NetPayable, VatSettlementResponse? Settlement);
