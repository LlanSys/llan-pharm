namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

public sealed record StocktakeResponse(StocktakeSummary Summary, Guid CheckpointId, DateTimeOffset CheckpointAt,
    string? ReviewedBy, string? ReviewEvidence, IReadOnlyList<StocktakeLineResponse> Lines);
