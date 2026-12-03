using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockJournal.Entities;

public sealed class StockWindowSettlement : BaseEntity
{
    private StockWindowSettlement()
    {
    }
    [SetsRequiredMembers]
    public StockWindowSettlement(Guid id, Guid windowId, string canonical, string manifestHash, int allocationCount,
        long finalSequence, string finalHash, string actor, DateTimeOffset now, string keyId, string payload, string signature)
    {
        if (id == Guid.Empty || windowId == Guid.Empty)
        {
            throw new ArgumentException("Settlement scope is required.");
        }

        if (allocationCount is < 1 or > 5000 || finalSequence is < 0 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(allocationCount));
        }

        if (manifestHash.Length != 64 || finalHash.Length != 64)
        {
            throw new ArgumentException("Settlement hashes are required.");
        }

        Id = id;
        WindowId = windowId;
        Canonical = canonical;
        ManifestHash = manifestHash;
        AllocationCount = allocationCount;
        FinalSequence = finalSequence;
        FinalHash = finalHash;
        CreatedBy = actor;
        CompletedAt = now;
        KeyId = keyId;
        Payload = payload;
        Signature = signature;
    }
    public Guid WindowId
    {
        get; private set;
    }
    public string Canonical { get; private set; } = "";
    public string ManifestHash { get; private set; } = "";
    public int AllocationCount
    {
        get; private set;
    }
    public long FinalSequence
    {
        get; private set;
    }
    public string FinalHash { get; private set; } = "";
    public DateTimeOffset CompletedAt
    {
        get; private set;
    }
    public string KeyId { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public string Signature { get; private set; } = "";
}
