using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;

public sealed class StockTransfer : BaseEntity
{
    private StockTransfer()
    {
    }

    [SetsRequiredMembers]
    public StockTransfer(Guid id, Guid ownerId, Guid sourceId, Guid destinationId, string reference, string canonical, string actor)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(canonical);
        ArgumentNullException.ThrowIfNull(actor);
        Id = id;
        LegalOwnerId = ownerId;
        SourceId = sourceId;
        DestinationId = destinationId;
        Reference = reference.Trim().ToUpperInvariant();
        Canonical = canonical;
        CreatedBy = actor;
    }

    public DateTimeOffset? CancelledAt
    {
        get; private set;
    }
    public string? CancelledBy
    {
        get; private set;
    }
    public string? CancellationReason
    {
        get; private set;
    }

    public bool Cancel(string actor, string reason, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(actor) || string.IsNullOrWhiteSpace(reason))
        {
            return false;
        }

        if (IssuedAt.HasValue)
        {
            return false;
        }

        if (CancelledAt.HasValue)
        {
            return CancellationReason == reason.Trim();
        }

        CancelledAt = now;
        CancelledBy = actor;
        CancellationReason = reason.Trim();
        return true;
    }

    public Guid LegalOwnerId
    {
        get; private set;
    }
    public Guid SourceId
    {
        get; private set;
    }
    public Guid DestinationId
    {
        get; private set;
    }
    public string Reference { get; private set; } = "";
    public string Canonical { get; private set; } = "";
    public string? ApprovedBy
    {
        get; private set;
    }
    public DateTimeOffset? ApprovedAt
    {
        get; private set;
    }
    public string? ApprovalEvidence
    {
        get; private set;
    }
    public DateTimeOffset? IssuedAt
    {
        get; private set;
    }
    public Guid? IssueOperationId
    {
        get; private set;
    }
    public ICollection<StockTransferLine> Lines { get; private set; } = [];

    public bool Approve(string actor, string evidence, DateTimeOffset now)
    {
        if (CancelledAt.HasValue || actor == CreatedBy || string.IsNullOrWhiteSpace(evidence) || Lines.Count == 0)
        {
            return false;
        }

        if (ApprovedAt.HasValue)
        {
            return ApprovalEvidence == evidence.Trim();
        }

        ApprovedBy = actor;
        ApprovedAt = now;
        ApprovalEvidence = evidence.Trim();
        return true;
    }

    public bool Issue(Guid operationId, DateTimeOffset now)
    {
        return Issue(operationId, now, Lines.ToDictionary(x => x.BatchId, x => x.Quantity));
    }

    public bool Issue(Guid operationId, DateTimeOffset now, IReadOnlyDictionary<Guid, long> dispatched)
    {
        if (CancelledAt.HasValue || !ApprovedAt.HasValue || IssuedAt.HasValue || dispatched.Count == 0
            || dispatched.Any(pair => pair.Value <= 0 || !Lines.Any(x => x.BatchId == pair.Key && pair.Value <= x.Quantity)))
        {
            return false;
        }

        foreach (var line in Lines)
        {
            line.Dispatch(dispatched.GetValueOrDefault(line.BatchId));
        }

        IssueOperationId = operationId;
        IssuedAt = now;
        return true;
    }
}
