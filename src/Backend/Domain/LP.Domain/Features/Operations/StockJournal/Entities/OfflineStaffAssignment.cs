using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockJournal.Entities;

public sealed class OfflineStaffAssignment : BaseEntity
{
    private OfflineStaffAssignment()
    {
    }
    [SetsRequiredMembers]
    public OfflineStaffAssignment(Guid id, Guid branchId, string actorId, string actor, string reason, DateTimeOffset now)
    {
        if (id == Guid.Empty || branchId == Guid.Empty)
        {
            throw new ArgumentException("Assignment scope is required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Id = id;
        BranchId = branchId;
        ActorId = actorId;
        CreatedBy = actor;
        Reason = reason.Trim();
        GrantedAt = now;
    }
    public Guid BranchId
    {
        get; private set;
    }
    public string ActorId { get; private set; } = "";
    public string Reason { get; private set; } = "";
    public DateTimeOffset GrantedAt
    {
        get; private set;
    }
    public DateTimeOffset? RevokedAt
    {
        get; private set;
    }
    public string? RevokedBy
    {
        get; private set;
    }
    public string? RevocationReason
    {
        get; private set;
    }
    public void Revoke(string actor, string reason, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (RevokedAt.HasValue)
        {
            return;
        }

        RevokedAt = now;
        RevokedBy = actor;
        RevocationReason = reason.Trim();
    }
}
