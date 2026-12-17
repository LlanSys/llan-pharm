namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>HasAssets is false until the first asset is approved.</summary>
public sealed record AssetReconciliationResponse(Guid BookId, DateOnly AsAt, bool HasAssets, IReadOnlyList<AssetReconciliationRow> Rows);
