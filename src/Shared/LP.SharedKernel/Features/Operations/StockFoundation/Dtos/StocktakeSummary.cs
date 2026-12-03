namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record StocktakeSummary(Guid Id, Guid LocationId, string Reference, string OpenedBy, DateTimeOffset Cutoff,
    DateTimeOffset? SubmittedAt, DateTimeOffset? ReviewedAt, bool? Approved);
