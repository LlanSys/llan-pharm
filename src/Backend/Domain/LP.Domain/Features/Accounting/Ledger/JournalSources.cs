namespace LP.Domain.Features.Accounting.Ledger;

/// <summary>Source kinds owned by the ledger itself. Other contexts supply their own kinds through the posting contract.</summary>
public static class JournalSources
{
    public const string Manual = "Manual";
    public const string Opening = "Opening";
    public const string Reversal = "Reversal";
    public const string VatSettlement = "VatSettlement";
    public const string VatAdjustment = "VatAdjustment";
    public const string SupplierInvoice = "SupplierInvoice";
    public const string SupplierCreditNote = "SupplierCreditNote";
    public const string SupplierPayment = "SupplierPayment";
    public const string CashReceipt = "CashReceipt";
    public const string CashPayment = "CashPayment";
    public const string CashTransfer = "CashTransfer";

    /// <summary>Kinds the ledger posts itself; the posting contract refuses them from other contexts.</summary>
    public static bool IsLedgerOwned(string sourceKind)
    {
        return sourceKind is Manual or Opening or Reversal or VatSettlement or VatAdjustment or SupplierInvoice or SupplierCreditNote
            or SupplierPayment or CashReceipt or CashPayment or CashTransfer;
    }

    public static bool IsPreparedByPerson(string sourceKind)
    {
        return sourceKind is Manual or Opening;
    }
}
