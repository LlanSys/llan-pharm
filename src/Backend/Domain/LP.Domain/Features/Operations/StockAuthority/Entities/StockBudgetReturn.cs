using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockAuthority.Entities;

public sealed class StockBudgetReturn : BaseEntity
{
    private StockBudgetReturn()
    {
    }
    [SetsRequiredMembers]
    public StockBudgetReturn(Guid id, Guid windowId, Guid deviceId, Guid installationId, string manifestHash,
        int allocationCount, string canonical, string actor, string reason,
        DateTimeOffset completedAt, string keyId, string payload, string signature)
    {
        if (id == Guid.Empty || windowId == Guid.Empty || deviceId == Guid.Empty || installationId == Guid.Empty)
        {
            throw new ArgumentException("Return identity is required.");
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestHash);

        if (manifestHash.Length != 64 || manifestHash.Any(value => value is not (>= '0' and <= '9') and not (>= 'A' and <= 'F')))
        {
            throw new ArgumentException("A canonical manifest hash is required.", nameof(manifestHash));
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(canonical);
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);
        ArgumentException.ThrowIfNullOrWhiteSpace(signature);

        if (allocationCount is < 1 or > 5000)
        {
            throw new ArgumentOutOfRangeException(nameof(allocationCount));
        }
        Id = id;
        WindowId = windowId;
        DeviceId = deviceId;
        InstallationId = installationId;
        ManifestHash = manifestHash;
        AllocationCount = allocationCount;
        Canonical = canonical;
        CreatedBy = actor;
        Reason = reason.Trim();
        CompletedAt = completedAt;
        KeyId = keyId;
        Payload = payload;
        Signature = signature;
    }
    public Guid WindowId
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
    public string ManifestHash { get; private set; } = "";
    public int AllocationCount
    {
        get; private set;
    }
    public string Canonical { get; private set; } = "";
    public string Reason { get; private set; } = "";
    public DateTimeOffset CompletedAt
    {
        get; private set;
    }
    public string KeyId { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public string Signature { get; private set; } = "";
}
