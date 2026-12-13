namespace LP.Domain.Features.Operations.Contracts;

public sealed record StockFeedPage(IReadOnlyList<StockOccurrence> Occurrences, DateTimeOffset ScannedThrough, bool HasMore);
