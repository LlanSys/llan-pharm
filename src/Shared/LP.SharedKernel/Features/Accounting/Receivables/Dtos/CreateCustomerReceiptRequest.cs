namespace LP.SharedKernel.Features.Accounting.Receivables.Dtos;

/// <summary>
/// Kind is Receipt, Deposit or Refund. MoneyAccountId is the bank, cash or M-Pesa ledger account the money enters, or leaves for a
/// refund. Only a receipt is allocated to invoices when it posts; a deposit is used later. A refund names the receipt or deposit
/// whose unused money it gives back.
/// </summary>
public sealed record CreateCustomerReceiptRequest(Guid BookId, Guid CustomerId, string Kind, Guid MoneyAccountId, Guid? BranchId,
    DateOnly ReceiptDate, string Reference, decimal Amount, IReadOnlyList<ReceiptAllocationRequest> Allocations, Guid? RefundOfId = null);
