namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>
/// What is due for the months that have ended and are still open, assets that cannot post because their branch is inactive, and the
/// runs already posted.
/// </summary>
public sealed record DepreciationResponse(Guid BookId, IReadOnlyList<DepreciationDueResponse> Due, IReadOnlyList<string> Held,
    IReadOnlyList<DepreciationRunResponse> Runs);
