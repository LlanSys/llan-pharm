using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockAuthority.Entities;

public sealed class StockAuthorityWindow : BaseEntity
{
    private StockAuthorityWindow()
    {
    }
    [SetsRequiredMembers]
    public StockAuthorityWindow(Guid id, Guid branchId, Guid ownerId, Guid deviceId, Guid installationId,
        string reference, string canonical, string actor, DateTimeOffset startsAt, int minutes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentNullException.ThrowIfNull(canonical);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);

        if (minutes is < 1 or > 720)
        {
            throw new ArgumentOutOfRangeException(nameof(minutes));
        }
        Id = id;
        BranchId = branchId;
        LegalOwnerId = ownerId;
        DeviceId = deviceId;
        InstallationId = installationId;
        Reference = reference.Trim().ToUpperInvariant();
        Canonical = canonical;
        CreatedBy = actor;
        StartsAt = startsAt;
        ExpiresAt = startsAt.AddMinutes(minutes);
    }
    public Guid BranchId
    {
        get; private set;
    }
    public Guid LegalOwnerId
    {
        get; private set;
    }
    public Guid DeviceId
    {
        get; private set;
    }
    public Guid InstallationId
    {
        get; private set;
    }
    public string Reference { get; private set; } = "";
    public string Canonical { get; private set; } = "";
    public DateTimeOffset StartsAt
    {
        get; private set;
    }
    public DateTimeOffset ExpiresAt
    {
        get; private set;
    }
    public DateTimeOffset? ClosedAt
    {
        get; private set;
    }
    public string? ClosedBy
    {
        get; private set;
    }
    public string? ClosureReason
    {
        get; private set;
    }
    public Guid? BudgetReturnId
    {
        get; private set;
    }
    public void CloseAfterBudgetReturn(Guid returnId, string actor, string reason, DateTimeOffset instant)
    {
        if (returnId == Guid.Empty)
        {
            throw new ArgumentException("A durable return identity is required.", nameof(returnId));
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (ClosedAt.HasValue)
        {
            throw new InvalidOperationException("The window is already closed.");
        }
        BudgetReturnId = returnId;
        ClosedAt = instant;
        ClosedBy = actor;
        ClosureReason = reason.Trim();
    }
    public bool IsOpenAt(DateTimeOffset instant)
    {
        return !ClosedAt.HasValue && instant >= StartsAt && instant < ExpiresAt;
    }

    public void CloseUnused(string actor, string reason, DateTimeOffset instant)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (ClosedAt.HasValue)
        {
            return;
        }
        ClosedAt = instant;
        ClosedBy = actor;
        ClosureReason = reason.Trim();
    }
}
