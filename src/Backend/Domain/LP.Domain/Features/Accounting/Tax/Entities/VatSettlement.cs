using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Tax.Entities;

/// <summary>
/// Moves a period's VAT control balances to VAT payable. One person prepares it from the balances at the period end and
/// another posts it; posting refuses if the balances changed in between, so the posted amounts are the reviewed ones.
/// </summary>
public sealed class VatSettlement : BaseEntity
{
    private VatSettlement()
    {
    }

    [SetsRequiredMembers]
    public VatSettlement(Guid bookId, Guid periodId, int year, int periodNumber, DateOnly periodEnd, decimal outputBalance,
        decimal inputBalance, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        PeriodId = periodId;
        Year = year;
        PeriodNumber = periodNumber;
        PeriodEnd = periodEnd;
        OutputBalance = outputBalance;
        InputBalance = inputBalance;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public Guid PeriodId { get; private set; }
    public int Year { get; private set; }
    public int PeriodNumber { get; private set; }
    public DateOnly PeriodEnd { get; private set; }

    /// <summary>VAT output balance at the period end, credit positive.</summary>
    public decimal OutputBalance { get; private set; }

    /// <summary>VAT input balance at the period end, debit positive.</summary>
    public decimal InputBalance { get; private set; }

    /// <summary>Output less recoverable input: positive is owed to the tax authority, negative is a credit carried.</summary>
    public decimal NetPayable => OutputBalance - InputBalance;

    public VatDocumentStatus Status { get; private set; } = VatDocumentStatus.Draft;
    public Guid? JournalId { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }
    public string? PostedBy { get; private set; }
    public DateTimeOffset? DiscardedAt { get; private set; }
    public string? DiscardedBy { get; private set; }

    public bool CanPost(string actor)
    {
        return Status == VatDocumentStatus.Draft && !string.IsNullOrWhiteSpace(actor) && actor != CreatedBy;
    }

    public void MarkPosted(Guid journalId, string actor, DateTimeOffset now)
    {
        if (!CanPost(actor))
        {
            throw new InvalidOperationException("Only a draft prepared by someone else can be posted.");
        }

        Status = VatDocumentStatus.Posted;
        JournalId = journalId;
        PostedAt = now;
        PostedBy = actor;
        SetUpdatedInfo(actor, now);
    }

    public bool Discard(string actor, DateTimeOffset now)
    {
        if (Status != VatDocumentStatus.Draft)
        {
            return false;
        }

        Status = VatDocumentStatus.Discarded;
        DiscardedAt = now;
        DiscardedBy = actor;
        SetUpdatedInfo(actor, now);
        return true;
    }

    /// <summary>
    /// The settlement lines as (side, debit, credit) for the output account, the input account and VAT payable. A zero side
    /// is left out; the payable line balances the rest.
    /// </summary>
    public static IReadOnlyList<(VatSettlementSide Side, decimal Debit, decimal Credit)> Lines(decimal outputBalance, decimal inputBalance)
    {
        var lines = new List<(VatSettlementSide, decimal, decimal)>();

        if (outputBalance != 0)
        {
            lines.Add((VatSettlementSide.Output, Math.Max(outputBalance, 0), Math.Max(-outputBalance, 0)));
        }

        if (inputBalance != 0)
        {
            lines.Add((VatSettlementSide.Input, Math.Max(-inputBalance, 0), Math.Max(inputBalance, 0)));
        }

        var net = outputBalance - inputBalance;

        if (net != 0)
        {
            lines.Add((VatSettlementSide.Payable, Math.Max(-net, 0), Math.Max(net, 0)));
        }

        return lines;
    }
}
