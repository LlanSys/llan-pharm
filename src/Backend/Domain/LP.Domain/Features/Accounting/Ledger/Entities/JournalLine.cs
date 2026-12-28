using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

public sealed class JournalLine : BaseEntity
{
    private JournalLine()
    {
    }

    [SetsRequiredMembers]
    public JournalLine(Guid journalId, int lineNumber, Guid accountId, Guid? branchId, decimal debit, decimal credit,
        string? narration, string actor, TaxSnapshot? tax = null)
    {
        ArgumentNullException.ThrowIfNull(actor);
        JournalId = journalId;
        LineNumber = lineNumber;
        AccountId = accountId;
        BranchId = branchId;
        Debit = debit;
        Credit = credit;
        Narration = string.IsNullOrWhiteSpace(narration) ? null : narration.Trim();
        CreatedBy = actor;

        if (tax is not null)
        {
            TaxCodeId = tax.TaxCodeId;
            TaxCode = tax.Code;
            TaxDirection = tax.Direction;
            TaxRatePercent = tax.RatePercent;
            TaxRounding = tax.Rounding;
            TaxableAmount = tax.TaxableAmount;
            TaxAmount = tax.TaxAmount;
            TaxRecoverable = tax.Recoverable;
            TaxProductId = tax.ProductId;
            TaxInclusive = tax.TaxInclusive;
        }
    }

    public Guid JournalId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? BranchId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    public string? Narration { get; private set; }

    // The tax snapshot of a taxed line: all set together or all empty.
    public Guid? TaxCodeId { get; private set; }
    public string? TaxCode { get; private set; }
    public TaxDirection? TaxDirection { get; private set; }
    public decimal? TaxRatePercent { get; private set; }
    public TaxRounding? TaxRounding { get; private set; }
    public decimal? TaxableAmount { get; private set; }
    public decimal? TaxAmount { get; private set; }
    public bool? TaxRecoverable { get; private set; }
    public Guid? TaxProductId { get; private set; }

    /// <summary>The tax was taken out of a price that included it. False for untaxed lines and for tax added to a net amount.</summary>
    public bool TaxInclusive { get; private set; }

    public TaxSnapshot? Tax => TaxCodeId is { } code
        ? new TaxSnapshot(code, TaxCode!, TaxDirection!.Value, TaxRatePercent!.Value, TaxRounding!.Value, TaxableAmount!.Value,
            TaxAmount!.Value, TaxRecoverable!.Value, TaxProductId, TaxInclusive)
        : null;

    /// <summary>A line carries exactly one positive side.</summary>
    public bool IsOneSided => LedgerAmounts.IsValid(Debit) && LedgerAmounts.IsValid(Credit)
        && ((Debit > 0 && Credit == 0) || (Credit > 0 && Debit == 0));
}
