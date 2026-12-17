namespace LP.SharedKernel.Features.Accounting.Assets.Dtos;

/// <summary>For a draft, the depreciation, carrying amount, tax and gain or loss are what posting it now would give.</summary>
public sealed record AssetDisposalResponse(Guid Id, Guid AssetId, string AssetCode, string AssetName, Guid BranchId, string Kind,
    DateOnly DisposalDate, string Reason, decimal Proceeds, decimal TaxAmount, string? MoneyAccount, Guid? MoneyBranchId, string? Reference,
    decimal DepreciationAdjustment, decimal CarryingAmount, decimal GainOrLoss, string Status, string PreparedById, string PreparedBy,
    DateTimeOffset CreatedAt, string? PostedBy, DateTimeOffset? PostedAt, Guid? JournalId);
