namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

public sealed record AssetCategoryResponse(Guid Id, Guid BookId, string Name, Guid AssetAccountId, string AssetAccount, int UsefulLifeMonths,
    bool IsActive);
