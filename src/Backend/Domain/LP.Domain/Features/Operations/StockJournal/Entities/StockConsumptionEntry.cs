using LP.Domain.Shared.Entities;
using System.Diagnostics.CodeAnalysis;
namespace LP.Domain.Features.Operations.StockJournal.Entities;

public sealed class StockConsumptionEntry : BaseEntity
{
    private StockConsumptionEntry()
    {
    }
    [SetsRequiredMembers]
    public StockConsumptionEntry(Guid id, Guid windowId, Guid authorityId, long sequence, string previousHash,
        string hash, string reference, string payload, string signature, string actor, DateTimeOffset occurredAt, DateTimeOffset acceptedAt)
    {
        if (id == Guid.Empty || windowId == Guid.Empty || authorityId == Guid.Empty)
        {
            throw new ArgumentException("Journal scope is required.");
        }

        if (sequence is < 1 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence));
        }

        if (previousHash.Length != 64 || hash.Length != 64)
        {
            throw new ArgumentException("Chain hashes are required.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ActorId = actor;
        Reference = reference.Trim();
        Id = id;
        WindowId = windowId;
        AuthorityId = authorityId;
        Sequence = sequence;
        PreviousHash = previousHash;
        Hash = hash;
        Payload = payload;
        Signature = signature;
        CreatedBy = actor;
        OccurredAt = occurredAt;
        AcceptedAt = acceptedAt;
    }
    public string ActorId { get; private set; } = "";
    public string Reference { get; private set; } = "";
    public Guid WindowId
    {
        get; private set;
    }
    public Guid AuthorityId
    {
        get; private set;
    }
    public long Sequence
    {
        get; private set;
    }
    public string PreviousHash { get; private set; } = "";
    public string Hash { get; private set; } = "";
    public string Payload { get; private set; } = "";
    public string Signature { get; private set; } = "";
    public DateTimeOffset OccurredAt
    {
        get; private set;
    }
    public DateTimeOffset AcceptedAt
    {
        get; private set;
    }
}
