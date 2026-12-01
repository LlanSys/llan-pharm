using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;

public sealed class ProductPackChange : BaseEntity
{
    private ProductPackChange()
    {
    }

    [SetsRequiredMembers]
    public ProductPackChange(Guid operationId, Guid packId, string action, string? name, long? units,
        string reason, string actor, DateTimeOffset now)
    {
        if (action is not ("Revise" or "Retire")
            || (action == "Revise" && (string.IsNullOrWhiteSpace(name) || units is null or < 1 or > 1_000_000_000))
            || (action == "Retire" && (name is not null || units is not null)))
        {
            throw new ArgumentException("Pack change fields must match the action.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        OperationId = operationId;
        PackId = packId;
        Action = action;
        ProposedName = name?.Trim();
        ProposedUnits = units;
        Reason = reason.Trim();
        CreatedBy = actor;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public Guid PackId { get; private set; }
    public ProductPack Pack { get; private set; } = null!;
    public string Action { get; private set; } = "";
    public string? ProposedName { get; private set; }
    public long? ProposedUnits { get; private set; }
    public string Reason { get; private set; } = "";
    public Guid? ReviewOperationId { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewEvidence { get; private set; }
    public bool? Approved { get; private set; }
    public Guid? ReplacementId { get; private set; }

    public bool TryReview(Guid operationId, bool approve, string evidence, Guid? replacement, string actor, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(evidence);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        if (ReviewOperationId.HasValue || actor == CreatedBy || (approve && Action == "Revise") != replacement.HasValue)
        {
            return false;
        }

        ReviewOperationId = operationId;
        ReviewedBy = actor;
        ReviewedAt = now;
        ReviewEvidence = evidence.Trim();
        Approved = approve;
        ReplacementId = replacement;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
