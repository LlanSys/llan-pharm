namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

public sealed record CreateAssetCategoryRequest(Guid BookId, string Name, Guid AssetAccountId, int UsefulLifeMonths);
