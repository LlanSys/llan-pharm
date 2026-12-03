namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record ReorderProposalResponse(Guid LocationId, Guid ProductId, string Product, string BaseUnit, DateTimeOffset AsOf,
    long Minimum, long Target, decimal EligibleOnHand, decimal ReservedForTills, decimal Available,
    decimal EligibleInbound, decimal UnresolvedInbound, decimal PlannedInbound, decimal PendingReceipts,
    int OpenTillWindows, int ExpiredTillWindows, DateTimeOffset? LatestTillSettlementAt, long SupplyMultiple,
    decimal? ProposedUnits, string? IncompleteReason);
