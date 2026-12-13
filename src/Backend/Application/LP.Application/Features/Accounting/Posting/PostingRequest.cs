namespace LP.Application.Features.Accounting.Posting;

/// <summary>
/// A committed source occurrence that another context asks the ledger to post. The pair of source kind and source key
/// identifies the occurrence: submitting it again returns the journal already posted.
/// </summary>
public sealed record PostingRequest(Guid LegalOwnerId, string SourceKind, string SourceKey, DateOnly TransactionDate,
    string Narration, IReadOnlyList<PostingLine> Lines);
