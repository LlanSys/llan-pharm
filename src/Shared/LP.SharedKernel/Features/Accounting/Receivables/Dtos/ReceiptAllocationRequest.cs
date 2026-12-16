namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

public sealed record ReceiptAllocationRequest(Guid InvoiceId, decimal Amount);
