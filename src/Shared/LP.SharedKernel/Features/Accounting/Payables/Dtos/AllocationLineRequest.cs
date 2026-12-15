namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record AllocationLineRequest(Guid InvoiceId, decimal Amount);
