namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>Balance is what is owed to the supplier from posted documents: positive when the pharmacy owes, negative for an advance.</summary>
public sealed record SupplierResponse(Guid Id, Guid BookId, string Code, string Name, string? KraPin, int PaymentTermsDays,
    Guid? DefaultExpenseAccountId, Guid PayablesAccountId, string PayablesAccount, bool IsActive, decimal Balance);
