namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>Sets unused money (a posted receipt, deposit or credit note) against an open invoice of the same customer.</summary>
public sealed record AllocateCustomerCreditRequest(Guid SourceId, Guid InvoiceId, decimal Amount, DateOnly Date);
