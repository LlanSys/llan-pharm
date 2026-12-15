namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

public sealed record SupplierPaymentResponse(Guid Id, Guid BookId, Guid SupplierId, string Supplier, Guid PaymentAccountId,
    string PaymentAccount, Guid? BranchId, DateOnly PaymentDate, string Reference, decimal Amount, decimal Allocated, decimal Unallocated,
    string Status, string CreatedBy, string CreatedByName, DateTimeOffset CreatedAt, string? PostedBy, string? PostedByName, DateTimeOffset? PostedAt, Guid? JournalId,
    IReadOnlyList<SupplierAllocationResponse> Allocations);
