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
    public const string CustomerReceipt = "CustomerReceipt";
    public const string CustomerDeposit = "CustomerDeposit";
    public const string CustomerRefund = "CustomerRefund";
    public const string CustomerDepositUsed = "CustomerDepositUsed";

    /// <summary>A completed sale: revenue, VAT and how it was paid. Its stock cost posts as its own occurrence.</summary>
    public const string Sale = "Sale";

    public const string SaleReturn = "SaleReturn";
    public const string SaleCost = "SaleCost";
    public const string SaleReturnCost = "SaleReturnCost";
    public const string ProviderSettlement = "ProviderSettlement";

    /// <summary>One month of depreciation for every asset in use.</summary>
    public const string Depreciation = "Depreciation";

    public const string AssetDisposal = "AssetDisposal";

    /// <summary>Takes back the depreciation of an asset registered by mistake.</summary>
    public const string AssetCorrection = "AssetCorrection";

    /// <summary>Moves a year's income and expenses to retained earnings. Reports of a year's profit leave it out.</summary>
    public const string YearEndClose = "YearEndClose";

    /// <summary>Kinds the ledger posts itself; the posting contract refuses them from other contexts.</summary>
    public static bool IsLedgerOwned(string sourceKind)
    {
        return sourceKind is Manual or Opening or Reversal or VatSettlement or VatAdjustment or SupplierInvoice or SupplierCreditNote
            or SupplierPayment or CashReceipt or CashPayment or CashTransfer or CustomerReceipt or CustomerDeposit or CustomerRefund
            or CustomerDepositUsed or Sale or SaleReturn or SaleCost or SaleReturnCost or ProviderSettlement or YearEndClose
            or Depreciation or AssetDisposal or AssetCorrection;
    }

    public static bool IsPreparedByPerson(string sourceKind)
    {
        return sourceKind is Manual or Opening;
    }
}
