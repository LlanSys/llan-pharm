namespace LP.Domain.Features.Operations.StockFoundation.Contracts;

public sealed record StockReorderPosition(decimal EligibleOnHand, decimal ReservedForTills, decimal Available,
    decimal EligibleInbound, decimal UnresolvedInbound, decimal PlannedInbound, decimal PendingReceipts, bool IsConsistent);
