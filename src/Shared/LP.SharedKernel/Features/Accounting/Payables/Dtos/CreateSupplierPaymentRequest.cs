namespace LP.SharedKernel.Features.Accounting.Payables.Dtos;

/// <summary>
/// PaymentAccountId is the bank, cash or M-Pesa ledger account the money leaves. Allocations set the payment against open
/// invoices when it posts; what is left stays on the supplier as an advance.
/// </summary>
public sealed record CreateSupplierPaymentRequest(Guid BookId, Guid SupplierId, Guid PaymentAccountId, Guid? BranchId, DateOnly PaymentDate,
    string Reference, decimal Amount, IReadOnlyList<AllocationLineRequest> Allocations);
