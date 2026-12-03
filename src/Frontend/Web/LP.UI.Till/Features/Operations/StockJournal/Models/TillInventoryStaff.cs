namespace LP.UI.Till.Features.Operations.StockJournal.Models;

internal sealed record TillInventoryStaff(Guid Id, string ActorId, DateTimeOffset ExpiresAt, bool Revoked, bool Available);
