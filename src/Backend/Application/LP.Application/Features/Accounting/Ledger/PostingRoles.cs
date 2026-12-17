namespace LP.Application.Features.Accounting.Ledger;

/// <summary>Posting roles that automatic sources resolve to accounts through each book's mappings.</summary>
public static class PostingRoles
{
    public const string OpeningBalanceEquity = "opening-balance-equity";
    public const string RetainedEarnings = "retained-earnings";
    public const string CurrentYearEarnings = "current-year-earnings";
    public const string Inventory = "inventory";
    public const string InventoryInTransit = "inventory-in-transit";
    public const string CostOfSales = "cost-of-sales";
    public const string StockLossExpiry = "stock-loss-expiry";
    public const string StockLossDamage = "stock-loss-damage";
    public const string StockLossTheft = "stock-loss-theft";
    public const string StockWriteDown = "stock-write-down";
    public const string StocktakeVariance = "stocktake-variance";
    public const string TradePayables = "trade-payables";
    public const string GoodsReceivedNotInvoiced = "grni";
    public const string VatInput = "vat-input";
    public const string VatOutput = "vat-output";
    public const string VatPayable = "vat-payable";
    public const string SalesStandardRated = "sales-standard-rated";
    public const string SalesZeroRated = "sales-zero-rated";
    public const string SalesExempt = "sales-exempt";
    public const string SalesNonMedicine = "sales-non-medicine";
    public const string TradeReceivables = "trade-receivables";
    public const string SchemeReceivables = "scheme-receivables";
    public const string CustomerDeposits = "customer-deposits";
    public const string CashOnHand = "cash-on-hand";
    public const string MpesaTillClearing = "mpesa-till-clearing";
    public const string CardClearing = "card-clearing";
    public const string BankCharges = "bank-charges";
    public const string Depreciation = "depreciation";
    public const string AccumulatedDepreciation = "accumulated-depreciation";

    /// <summary>Takes the sale price (credit) and the carrying amount (debit) of an asset that leaves, so its balance is the gain or loss.</summary>
    public const string AssetDisposal = "asset-disposal";

    public static IReadOnlyList<string> All { get; } =
    [
        OpeningBalanceEquity, RetainedEarnings, CurrentYearEarnings, Inventory, InventoryInTransit, CostOfSales, StockLossExpiry,
        StockLossDamage, StockLossTheft, StockWriteDown, StocktakeVariance, TradePayables, GoodsReceivedNotInvoiced,
        VatInput, VatOutput, VatPayable, SalesStandardRated, SalesZeroRated, SalesExempt, SalesNonMedicine, TradeReceivables, SchemeReceivables, CustomerDeposits, CashOnHand,
        MpesaTillClearing, CardClearing, BankCharges, Depreciation, AccumulatedDepreciation, AssetDisposal
    ];
}
