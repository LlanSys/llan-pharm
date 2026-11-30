namespace LP.UI.Till.Features.Operations.StockJournal.Models;

internal sealed record TillInventoryGrant(Guid Id, string ProductName, string Lot, string BaseUnit, long Remaining, string State);
