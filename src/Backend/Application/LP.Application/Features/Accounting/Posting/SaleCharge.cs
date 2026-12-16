namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// The part of a sale one customer account owes: a credit customer, or the scheme's share beside the patient's co-pay. It becomes
/// that customer's invoice; on a return it becomes a credit note. DueDate is optional: the customer's terms set it.
/// </summary>
public sealed record SaleCharge(Guid CustomerId, decimal Amount, DateOnly? DueDate = null);
