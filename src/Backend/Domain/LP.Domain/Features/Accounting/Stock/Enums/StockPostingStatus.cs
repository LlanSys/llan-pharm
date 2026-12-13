namespace LP.Domain.Features.Accounting.Stock.Enums;

/// <summary>Where a stock occurrence stands on its way into the ledger (FIN-03).</summary>
public enum StockPostingStatus
{
    /// <summary>Received from Operations and not yet posted, or waiting behind an earlier exception for the same product.</summary>
    Pending,

    /// <summary>Valued and posted; the journal is linked.</summary>
    Posted,

    /// <summary>Refused with a reason a person can act on; retried on every run and from the exceptions screen.</summary>
    Failed,

    /// <summary>Valued, but with no journal by policy: offline consumption waiting for its sale, or a zero value.</summary>
    Ignored
}
