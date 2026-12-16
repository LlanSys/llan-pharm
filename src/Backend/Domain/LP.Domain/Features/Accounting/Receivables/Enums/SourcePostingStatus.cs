namespace LP.Domain.Features.Accounting.Receivables.Enums;

public enum SourcePostingStatus
{
    /// <summary>Recorded and not yet tried.</summary>
    Pending,

    /// <summary>In the ledger. Final.</summary>
    Posted,

    /// <summary>Refused by the ledger; it is tried again once its cause is fixed.</summary>
    Failed
}
