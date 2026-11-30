namespace LP.UI.Till.Features.Operations.StockJournal.Models;

internal sealed record TillInventoryStatus(Guid WindowId, long Sequence, long AcceptedSequence, int Pending, bool Frozen, bool Settled, bool Blocked, string? ActorId, string? Handoff, int Page, bool HasMore, IReadOnlyList<TillInventoryStaff> Staff, IReadOnlyList<TillInventoryGrant> Grants, IReadOnlyList<TillInventoryEntry> Entries);
