using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Payables.Entities;

/// <summary>
/// One expense line of a supplier invoice or credit note: the account and branch it charges, its net amount and the input tax
/// snapshot taken when it was entered. Tax that cannot be claimed is part of the line's cost.
/// </summary>
public sealed class SupplierDocumentLine : BaseEntity
{
    private SupplierDocumentLine()
    {
    }

    [SetsRequiredMembers]
    public SupplierDocumentLine(Guid documentId, int lineNumber, Guid accountId, Guid? branchId, string description, TaxSnapshot tax,
        string actor)
    {
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(tax);
        ArgumentNullException.ThrowIfNull(actor);

        if (tax.Direction != TaxDirection.Input)
        {
            throw new ArgumentException("Supplier lines carry input tax.", nameof(tax));
        }

        DocumentId = documentId;
        LineNumber = lineNumber;
        AccountId = accountId;
        BranchId = branchId;
        Description = description.Trim();
        NetAmount = tax.TaxableAmount;
        TaxCodeId = tax.TaxCodeId;
        TaxCode = tax.Code;
        TaxRatePercent = tax.RatePercent;
        TaxRounding = tax.Rounding;
        TaxAmount = tax.TaxAmount;
        TaxRecoverable = tax.Recoverable;
        CreatedBy = actor;
    }

    public Guid DocumentId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? BranchId { get; private set; }
    public string Description { get; private set; } = "";
    public decimal NetAmount { get; private set; }
    public Guid TaxCodeId { get; private set; }
    public string TaxCode { get; private set; } = "";
    public decimal TaxRatePercent { get; private set; }
    public TaxRounding TaxRounding { get; private set; }
    public decimal TaxAmount { get; private set; }
    public bool TaxRecoverable { get; private set; }

    public TaxSnapshot Tax => new(TaxCodeId, TaxCode, TaxDirection.Input, TaxRatePercent, TaxRounding, NetAmount, TaxAmount, TaxRecoverable, null);

    /// <summary>What the line costs in the ledger: the net amount plus any tax that cannot be claimed back.</summary>
    public decimal Cost => NetAmount + (TaxRecoverable ? 0m : TaxAmount);

    public decimal Gross => NetAmount + TaxAmount;
}
