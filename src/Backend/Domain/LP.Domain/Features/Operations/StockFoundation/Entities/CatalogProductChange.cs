using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;

public sealed class CatalogProductChange : BaseEntity
{
    private CatalogProductChange()
    {
    }

    [SetsRequiredMembers]
    public CatalogProductChange(Guid operationId, Guid productId, int expectedVersion, string prior, string? proposed,
        string reason, string actor, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expectedVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(prior);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        OperationId = operationId;
        ProductId = productId;
        ExpectedVersion = expectedVersion;
        PreviousTerms = prior;
        ProposedTerms = proposed;
        Reason = reason.Trim();
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid ProductId { get; private set; }
    public int ExpectedVersion { get; private set; }
    public string PreviousTerms { get; private set; } = "";
    public string? ProposedTerms { get; private set; }
    public string Reason { get; private set; } = "";
    public Guid? ReviewOperationId { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewEvidence { get; private set; }
    public bool? Approved { get; private set; }
    public int? PublishedVersion { get; private set; }

    public bool TryReview(Guid operationId, bool approve, string evidence, string actor, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(evidence);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        if (ReviewOperationId.HasValue || actor == CreatedBy)
        {
            return false;
        }

        ReviewOperationId = operationId;
        Approved = approve;
        ReviewedBy = actor;
        ReviewedAt = now;
        ReviewEvidence = evidence.Trim();
        PublishedVersion = approve ? checked(ExpectedVersion + 1) : null;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
