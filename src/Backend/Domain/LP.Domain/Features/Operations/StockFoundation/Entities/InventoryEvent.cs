using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public sealed class InventoryEvent : BaseEntity
{
    private InventoryEvent()
    {
    }

    [SetsRequiredMembers]
    public InventoryEvent(Guid id, string kind, Guid sourceId, string canonical,
        string actor, DateTimeOffset now, string? reference = null)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ArgumentNullException.ThrowIfNull(canonical);
        ArgumentNullException.ThrowIfNull(actor);
        Id = id;
        Kind = kind;
        SourceId = sourceId;
        Canonical = canonical;
        CreatedBy = actor;
        OccurredAt = now;
        Reference = reference?.Trim().ToUpperInvariant();

        if (kind == "TransferReceived" && string.IsNullOrWhiteSpace(Reference))
        {
            throw new ArgumentException("A transfer receipt requires its source reference.", nameof(reference));
        }
    }

    public string Kind { get; private set; } = "";
    public Guid SourceId { get; private set; }
    public string? Reference { get; private set; }
    public string Canonical { get; private set; } = "";
    public DateTimeOffset OccurredAt { get; private set; }
}
