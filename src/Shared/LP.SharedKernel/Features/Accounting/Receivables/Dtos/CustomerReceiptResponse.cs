namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>Unused is what is neither allocated nor refunded. It is zero for a refund and for a discarded draft.</summary>
public sealed record CustomerReceiptResponse(Guid Id, Guid BookId, Guid CustomerId, string Customer, string Kind, Guid MoneyAccountId,
    string MoneyAccount, Guid? BranchId, DateOnly ReceiptDate, string Reference, decimal Amount, decimal Allocated, decimal Refunded,
    decimal Unused, Guid? RefundOfId, string? RefundOfReference, string Status, string CreatedBy, string CreatedByName,
    DateTimeOffset CreatedAt, string? PostedBy, string? PostedByName, DateTimeOffset? PostedAt, Guid? JournalId,
    IReadOnlyList<CustomerAllocationResponse> Allocations);
