using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;

public sealed class TransferDiscrepancy : BaseEntity
{
    private TransferDiscrepancy()
    {
    }

    [SetsRequiredMembers]
    public TransferDiscrepancy(Guid id, Guid transferLineId, long quantity, string reference, string reason,
        string actor, DateTimeOffset now)
    {
        Id = id;
        TransferLineId = transferLineId;
        Quantity = quantity;
        Reference = reference.Trim().ToUpperInvariant();
        Reason = reason.Trim();
        CreatedBy = actor;
        ReportedAt = now;
    }

    public Guid TransferLineId
    {
        get; private set;
    }
    public long Quantity
    {
        get; private set;
    }
    public string Reference { get; private set; } = "";
    public string Reason { get; private set; } = "";
    public DateTimeOffset ReportedAt
    {
        get; private set;
    }
    public bool? ConfirmedLoss
    {
        get; private set;
    }
    public DateTimeOffset? ReviewedAt
    {
        get; private set;
    }
    public string? ReviewedBy
    {
        get; private set;
    }
    public string? ReviewEvidence
    {
        get; private set;
    }

    public bool CanReview(string actor)
    {
        return ReviewedAt is null && actor != CreatedBy;
    }

    public void Review(string actor, bool confirmLoss, string evidence, DateTimeOffset now)
    {
        ConfirmedLoss = confirmLoss;
        ReviewedAt = now;
        ReviewedBy = actor;
        ReviewEvidence = evidence.Trim();
    }
}
