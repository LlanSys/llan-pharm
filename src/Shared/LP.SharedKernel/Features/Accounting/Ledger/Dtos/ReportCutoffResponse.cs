namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>
/// How complete a report is: the last journal it could hold, and what is dated up to its end but not in the ledger yet.
/// </summary>
public sealed record ReportCutoffResponse(DateTimeOffset GeneratedAt, long LastJournalNumber, int PendingPostings, int FailedPostings, int Drafts,
    int LateJournals, IReadOnlyList<string> OpenPeriods);
