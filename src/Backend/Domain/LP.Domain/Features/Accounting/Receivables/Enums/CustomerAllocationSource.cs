namespace LP.Domain.Features.Accounting.Receivables.Enums;

/// <summary>What settles part of a customer invoice. A deposit is a receipt too.</summary>
public enum CustomerAllocationSource
{
    Receipt,
    CreditNote
}
