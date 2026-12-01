namespace LP.UI.Till.Features.Operations.StockJournal.Models;

internal sealed record TillInventoryGrant(Guid Id, Guid ProductId, string ProductName, string Lot, string BaseUnit, DateOnly? ExpiryDate,
    long Remaining, string State, bool CanUse, long SupplyIncrement = 1);
