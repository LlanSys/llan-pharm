namespace LP.SharedKernel.Features.Accounting.Tax.Dtos;

/// <summary>Side is Output or Input. Increase raises that VAT balance; the counter account takes the other side.</summary>
public sealed record CreateVatAdjustmentRequest(Guid BookId, string Side, bool Increase, decimal Amount, Guid CounterAccountId,
    Guid? BranchId, DateOnly TransactionDate, string Reason);
