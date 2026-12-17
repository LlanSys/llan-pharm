namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>Number is 1 for the month's first run; later runs charge assets registered after it.</summary>
public sealed record DepreciationRunResponse(Guid Id, DateOnly Month, int Number, int AssetCount, decimal Total, Guid JournalId, string RunBy,
    DateTimeOffset RunAt);
