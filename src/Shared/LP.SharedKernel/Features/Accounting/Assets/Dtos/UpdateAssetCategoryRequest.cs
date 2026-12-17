namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>The asset account is fixed when the category is created.</summary>
public sealed record UpdateAssetCategoryRequest(string Name, int UsefulLifeMonths, bool IsActive);
