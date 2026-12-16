namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>
/// The statement balance on a date, plus ledger lines the statement did not show by then, less statement lines the ledger did not
/// hold by then, against the ledger balance. StatementDate is the day the imported statements reach; after it the balance is stale.
/// </summary>
public sealed record CashReconciliationResponse(Guid CashAccountId, string Name, string Account, DateOnly AsAt, DateOnly? StatementDate, decimal StatementBalance,
    IReadOnlyList<CashLedgerLineResponse> LedgerOnly, decimal LedgerOnlyTotal, IReadOnlyList<StatementLineResponse> StatementOnly,
    decimal StatementOnlyTotal, decimal ExpectedLedgerBalance, decimal LedgerBalance, decimal Difference);
