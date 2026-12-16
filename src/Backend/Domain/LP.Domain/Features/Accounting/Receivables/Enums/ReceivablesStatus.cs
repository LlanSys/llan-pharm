namespace LP.Domain.Features.Accounting.Receivables.Enums;

/// <summary>A receipt is prepared as a draft, then posted by a second person or discarded. Posted receipts never change.</summary>
public enum ReceivablesStatus
{
    Draft,
    Posted,
    Discarded
}
