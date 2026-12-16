namespace LP.Domain.Features.Accounting.Cash.Enums;

public enum CashAccountKind
{
    Bank = 1,
    Mpesa = 2,

    /// <summary>Notes and coins, such as a branch's cash on hand or till float. It has no statement to import.</summary>
    Cash = 3
}
