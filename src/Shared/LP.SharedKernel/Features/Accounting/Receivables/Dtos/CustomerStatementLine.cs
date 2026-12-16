namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>Kind is Invoice, CreditNote, Receipt, Refund or DepositUsed. Charges raise what is owed; receipts and credits lower it.</summary>
public sealed record CustomerStatementLine(DateOnly Date, string Kind, string Reference, decimal Charges, decimal ReceiptsAndCredits,
    decimal Balance);
