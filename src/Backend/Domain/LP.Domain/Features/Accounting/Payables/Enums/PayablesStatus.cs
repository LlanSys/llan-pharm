namespace LP.Domain.Features.Accounting.Payables.Enums;

/// <summary>A payables document is prepared as a draft, then posted by a second person or discarded. Posted documents never change.</summary>
public enum PayablesStatus
{
    Draft,
    Posted,
    Discarded
}
