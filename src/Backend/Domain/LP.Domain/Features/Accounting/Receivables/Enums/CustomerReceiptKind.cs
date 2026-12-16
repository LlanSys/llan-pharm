namespace LP.Domain.Features.Accounting.Receivables.Enums;

/// <summary>Money from a customer for what they owe, money held for later, or unused money given back.</summary>
public enum CustomerReceiptKind
{
    Receipt,
    Deposit,
    Refund
}
