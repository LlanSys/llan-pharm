namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>
/// Kind is Sale, WriteOff or Correction. Proceeds is the sale price before VAT; the money account, tax code and reference belong to a
/// sale only.
/// </summary>
public sealed record CreateAssetDisposalRequest(Guid AssetId, string Kind, DateOnly DisposalDate, string Reason, decimal Proceeds, Guid? TaxCodeId,
    Guid? MoneyAccountId, Guid? MoneyBranchId, string? Reference);
