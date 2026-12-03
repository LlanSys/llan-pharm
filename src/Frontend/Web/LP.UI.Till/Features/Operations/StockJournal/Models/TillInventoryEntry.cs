namespace LP.UI.Till.Features.Operations.StockJournal.Models;

internal sealed record TillInventoryEntry(Guid Id, long Sequence, string Reference, DateTimeOffset OccurredAt, bool Acknowledged);
