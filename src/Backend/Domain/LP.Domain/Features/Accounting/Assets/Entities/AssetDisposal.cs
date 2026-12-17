using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Assets.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Assets.Entities;

/// <summary>
/// An asset leaving the register: sold, written off, or taken back as a registration mistake. One person prepares it and another
/// posts it. Posting works out the figures, so a draft never goes stale when a depreciation run passes it.
/// </summary>
public sealed class AssetDisposal : BaseEntity
{
    private AssetDisposal()
    {
    }

    [SetsRequiredMembers]
    public AssetDisposal(Guid bookId, Guid assetId, AssetDisposalKind kind, DateOnly disposalDate, string reason, DisposalProceeds? proceeds,
        string actor)
    {
        ArgumentNullException.ThrowIfNull(reason);
        ArgumentNullException.ThrowIfNull(actor);

        if ((kind == AssetDisposalKind.Sale) != proceeds is not null)
        {
            throw new ArgumentException("A sale has proceeds; a write-off and a correction have none.", nameof(proceeds));
        }

        if (proceeds is { Net: <= 0m })
        {
            throw new ArgumentOutOfRangeException(nameof(proceeds), "Proceeds are a positive amount.");
        }

        BookId = bookId;
        AssetId = assetId;
        Kind = kind;
        DisposalDate = disposalDate;
        Reason = reason.Trim();
        Proceeds = proceeds?.Net ?? 0m;
        TaxCodeId = proceeds?.TaxCodeId;
        MoneyAccountId = proceeds?.MoneyAccountId;
        MoneyBranchId = proceeds?.MoneyBranchId;
        Reference = string.IsNullOrWhiteSpace(proceeds?.Reference) ? null : proceeds.Reference.Trim();
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }
    public Guid AssetId
    {
        get; private set;
    }
    public AssetDisposalKind Kind
    {
        get; private set;
    }
    public DateOnly DisposalDate
    {
        get; private set;
    }
    public string Reason { get; private set; } = "";

    /// <summary>The sale price before VAT.</summary>
    public decimal Proceeds
    {
        get; private set;
    }
    public Guid? TaxCodeId
    {
        get; private set;
    }
    public Guid? MoneyAccountId
    {
        get; private set;
    }
    public Guid? MoneyBranchId
    {
        get; private set;
    }
    public string? Reference
    {
        get; private set;
    }
    public AssetDisposalStatus Status { get; private set; } = AssetDisposalStatus.Draft;

    /// <summary>The VAT charged on the sale price, worked out when it posts.</summary>
    public decimal TaxAmount
    {
        get; private set;
    }

    /// <summary>Depreciation the disposal itself added (or took back, when negative) to reach the month before it.</summary>
    public decimal DepreciationAdjustment
    {
        get; private set;
    }

    /// <summary>Cost less all depreciation on the day it left.</summary>
    public decimal CarryingAmount
    {
        get; private set;
    }

    /// <summary>Sale price less the carrying amount: a gain, or a loss when negative.</summary>
    public decimal GainOrLoss
    {
        get; private set;
    }

    /// <summary>Null for a correction of an asset that was never depreciated: nothing had to post.</summary>
    public Guid? JournalId
    {
        get; private set;
    }
    public DateTimeOffset? PostedAt
    {
        get; private set;
    }
    public string? PostedBy
    {
        get; private set;
    }
    public DateTimeOffset? DiscardedAt
    {
        get; private set;
    }
    public string? DiscardedBy
    {
        get; private set;
    }

    /// <summary>Maker-checker: the person who posts differs from the person who prepared it.</summary>
    public bool CanPost(string actor)
    {
        return Status == AssetDisposalStatus.Draft && !string.IsNullOrWhiteSpace(actor) && !string.Equals(actor, CreatedBy, StringComparison.Ordinal);
    }

    public void MarkPosted(Guid? journalId, decimal adjustment, decimal carryingAmount, decimal taxAmount, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = AssetDisposalStatus.Posted;
        JournalId = journalId;
        DepreciationAdjustment = adjustment;
        CarryingAmount = carryingAmount;
        TaxAmount = taxAmount;
        GainOrLoss = Kind == AssetDisposalKind.Correction ? 0m : Proceeds - carryingAmount;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != AssetDisposalStatus.Draft)
        {
            return false;
        }

        Status = AssetDisposalStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
