namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>A Receipt or Payment names a counter account; a Transfer names the receiving cash account.</summary>
public sealed record CreateCashTransactionRequest(Guid BookId, string Kind, Guid CashAccountId, Guid? ToCashAccountId, Guid? CounterAccountId,
    Guid? CounterBranchId, DateOnly TransactionDate, string Reference, string Narration, decimal Amount, Guid? StatementLineId);
