namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>Kind is Invoice, CreditNote or Payment. Charges raise the balance owed; payments and credits lower it.</summary>
public sealed record SupplierStatementLine(DateOnly Date, string Kind, Guid DocumentId, string Reference, string Description, decimal Charges,
    decimal PaymentsAndCredits, decimal Balance);
