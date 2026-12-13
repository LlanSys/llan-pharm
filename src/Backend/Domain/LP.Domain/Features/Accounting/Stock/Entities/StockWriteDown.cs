using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Stock.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Stock.Entities;

/// <summary>
/// A write-down of a product's stock to net realisable value (near-expiry or damaged stock kept on hand). Prepared by
/// one person and posted by another; posting lowers the value and the average, never the quantity.
/// </summary>
public sealed class StockWriteDown : BaseEntity
{
    private StockWriteDown()
    {
    }

    [SetsRequiredMembers]
    public StockWriteDown(Guid bookId, Guid legalOwnerId, Guid branchId, Guid productId, string product, decimal amount,
        DateOnly transactionDate, string reason, string actor)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(reason);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        LegalOwnerId = legalOwnerId;
        BranchId = branchId;
        ProductId = productId;
        Product = product;
        Amount = amount;
        TransactionDate = transactionDate;
        Reason = reason.Trim();
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid LegalOwnerId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Product { get; private set; } = "";
    public decimal Amount { get; private set; }
    public DateOnly TransactionDate { get; private set; }
    public string Reason { get; private set; } = "";
    public WriteDownStatus Status { get; private set; } = WriteDownStatus.Draft;
    public Guid? JournalId { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTimeOffset? DiscardedAt { get; private set; }
    public string? DiscardedBy { get; private set; }

    /// <summary>Maker-checker: the person who posts differs from the person who prepared it.</summary>
    public bool CanPost(string actor)
    {
        return Status == WriteDownStatus.Draft && !string.IsNullOrWhiteSpace(actor) && actor != CreatedBy;
    }

    public void MarkPosted(Guid journalId, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = WriteDownStatus.Posted;
        JournalId = journalId;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != WriteDownStatus.Draft)
        {
            return false;
        }

        Status = WriteDownStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }
}
