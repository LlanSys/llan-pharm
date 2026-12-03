using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;

public sealed class Stocktake : BaseEntity
{
    private Stocktake()
    {
    }

    [SetsRequiredMembers]
    public Stocktake(Guid id, Guid locationId, string reference, string actor, DateTimeOffset cutoff)
    {
        Id = id;
        LocationId = locationId;
        Reference = reference.Trim().ToUpperInvariant();
        CreatedBy = actor;
        Cutoff = cutoff;
        CheckpointId = id;
        CheckpointAt = cutoff;
    }

    public Guid LocationId
    {
        get; private set;
    }
    public string Reference { get; private set; } = "";
    public DateTimeOffset Cutoff
    {
        get; private set;
    }
    public Guid CheckpointId
    {
        get; private set;
    }
    public DateTimeOffset CheckpointAt
    {
        get; private set;
    }
    public DateTimeOffset? SubmittedAt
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
    public bool? Approved
    {
        get; private set;
    }
    public ICollection<StocktakeLine> Lines { get; private set; } = [];

    public bool CanCount(string actor)
    {
        return actor == CreatedBy && SubmittedAt is null && ReviewedAt is null;
    }

    public void SetCheckpoint(Guid operationId, DateTimeOffset now)
    {
        CheckpointId = operationId;
        CheckpointAt = now;
    }

    public void Submit(DateTimeOffset now)
    {
        SubmittedAt = now;
    }

    public bool CanReview(string actor, bool approve)
    {
        return actor != CreatedBy && ReviewedAt is null && (!approve || SubmittedAt.HasValue);
    }

    public void Review(string actor, bool approve, string evidence, DateTimeOffset now)
    {
        ReviewedBy = actor;
        Approved = approve;
        ReviewEvidence = evidence.Trim();
        ReviewedAt = now;
    }
}
