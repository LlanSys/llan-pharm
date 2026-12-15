namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record UpdateSupplierRequest(string Name, string? KraPin, int PaymentTermsDays, Guid? DefaultExpenseAccountId, bool IsActive);
