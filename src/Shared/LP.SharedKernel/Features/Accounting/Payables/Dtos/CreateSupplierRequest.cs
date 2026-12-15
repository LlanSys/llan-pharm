namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>PayablesAccountId is optional: the book's trade-payables account is used when it is empty.</summary>
public sealed record CreateSupplierRequest(Guid BookId, string Code, string Name, string? KraPin, int PaymentTermsDays,
    Guid? DefaultExpenseAccountId, Guid? PayablesAccountId);
