using LP.Domain.Features.Accounting.Ledger.Enums;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// The starting chart of accounts for a pharmacy legal owner. It is copied into a new book and is editable afterwards.
/// No payroll processing accounts are included: payroll prepared elsewhere is recorded as a summary journal.
/// </summary>
internal static class PharmacyChartTemplate
{
    private const AccountType Asset = AccountType.Asset;
    private const AccountType Liability = AccountType.Liability;
    private const AccountType Equity = AccountType.Equity;
    private const AccountType Income = AccountType.Income;
    private const AccountType Expense = AccountType.Expense;

    public static IReadOnlyList<ChartTemplateAccount> Accounts
    {
        get;
    } =
    [
        new("1000", "Assets", Asset, null, IsHeader: true),
        new("1100", "Cash and bank", Asset, "1000", IsHeader: true),
        new("1110", "Cash on hand", Asset, "1100", RequiresBranch: true, Role: PostingRoles.CashOnHand),
        new("1120", "Till float", Asset, "1100", RequiresBranch: true),
        new("1130", "Bank current account", Asset, "1100"),
        new("1140", "M-Pesa paybill clearing", Asset, "1100"),
        new("1150", "M-Pesa till clearing", Asset, "1100", RequiresBranch: true, Role: PostingRoles.MpesaTillClearing),
        new("1160", "Card clearing", Asset, "1100", Role: PostingRoles.CardClearing),
        new("1200", "Receivables", Asset, "1000", IsHeader: true),
        new("1210", "Trade receivables", Asset, "1200", IsControl: true, Role: PostingRoles.TradeReceivables),
        new("1220", "Insurance and scheme receivables", Asset, "1200", IsControl: true, Role: PostingRoles.SchemeReceivables),
        new("1300", "Inventory", Asset, "1000", IsHeader: true),
        new("1310", "Inventory", Asset, "1300", IsControl: true, RequiresBranch: true, Role: PostingRoles.Inventory),
        new("1320", "Stock in transit", Asset, "1300", IsControl: true, Role: PostingRoles.InventoryInTransit),
        new("1400", "Tax and prepayments", Asset, "1000", IsHeader: true),
        new("1410", "VAT input", Asset, "1400", IsControl: true, Role: PostingRoles.VatInput),
        new("1420", "Prepayments", Asset, "1400"),
        new("1500", "Fixed assets", Asset, "1000", IsHeader: true),
        new("1510", "Fixtures, fittings and equipment", Asset, "1500", RequiresBranch: true),
        new("1520", "Cold-chain equipment", Asset, "1500", RequiresBranch: true),
        new("1530", "Computers and point-of-sale equipment", Asset, "1500", RequiresBranch: true),
        new("1590", "Accumulated depreciation", Asset, "1500", RequiresBranch: true, Role: PostingRoles.AccumulatedDepreciation),
        new("2000", "Liabilities", Liability, null, IsHeader: true),
        new("2100", "Trade payables", Liability, "2000", IsControl: true, Role: PostingRoles.TradePayables),
        new("2110", "Goods received not invoiced", Liability, "2000", IsControl: true, Role: PostingRoles.GoodsReceivedNotInvoiced),
        new("2200", "VAT output", Liability, "2000", IsControl: true, Role: PostingRoles.VatOutput),
        new("2210", "VAT payable", Liability, "2000", Role: PostingRoles.VatPayable),
        new("2300", "Customer deposits", Liability, "2000", IsControl: true, Role: PostingRoles.CustomerDeposits),
        new("2400", "Accruals", Liability, "2000"),
        new("2500", "Payroll liabilities", Liability, "2000"),
        new("3000", "Equity", Equity, null, IsHeader: true),
        new("3100", "Owner capital", Equity, "3000"),
        new("3200", "Retained earnings", Equity, "3000", SystemKey: PostingRoles.RetainedEarnings, Role: PostingRoles.RetainedEarnings),
        new("3300", "Current-year earnings", Equity, "3000", IsControl: true, SystemKey: PostingRoles.CurrentYearEarnings, Role: PostingRoles.CurrentYearEarnings),
        new("3900", "Opening balance equity", Equity, "3000", SystemKey: PostingRoles.OpeningBalanceEquity, Role: PostingRoles.OpeningBalanceEquity),
        new("4000", "Income", Income, null, IsHeader: true),
        new("4100", "Medicine sales - standard rated", Income, "4000", RequiresBranch: true, Role: PostingRoles.SalesStandardRated),
        new("4110", "Medicine sales - zero rated", Income, "4000", RequiresBranch: true, Role: PostingRoles.SalesZeroRated),
        new("4120", "Medicine sales - exempt", Income, "4000", RequiresBranch: true, Role: PostingRoles.SalesExempt),
        new("4200", "Non-medicine sales", Income, "4000", RequiresBranch: true, Role: PostingRoles.SalesNonMedicine),
        new("4300", "Dispensing and professional fees", Income, "4000", RequiresBranch: true),
        new("4800", "Discounts allowed", Income, "4000", RequiresBranch: true),
        new("4900", "Other income", Income, "4000"),
        new("4910", "Gain or loss on asset disposal", Income, "4000", RequiresBranch: true, Role: PostingRoles.AssetDisposal),
        new("5000", "Cost of sales", Expense, null, IsHeader: true),
        new("5100", "Cost of goods sold", Expense, "5000", RequiresBranch: true, Role: PostingRoles.CostOfSales),
        new("5200", "Stock losses - expiry", Expense, "5000", RequiresBranch: true, Role: PostingRoles.StockLossExpiry),
        new("5210", "Stock losses - damage", Expense, "5000", RequiresBranch: true, Role: PostingRoles.StockLossDamage),
        new("5220", "Stock losses - theft and unexplained", Expense, "5000", RequiresBranch: true, Role: PostingRoles.StockLossTheft),
        new("5300", "Stock write-down", Expense, "5000", RequiresBranch: true, Role: PostingRoles.StockWriteDown),
        new("5400", "Stocktake variance", Expense, "5000", RequiresBranch: true, Role: PostingRoles.StocktakeVariance),
        new("5500", "Supplier discounts received", Expense, "5000", RequiresBranch: true),
        new("6000", "Operating expenses", Expense, null, IsHeader: true),
        new("6100", "Rent and service charge", Expense, "6000", RequiresBranch: true),
        new("6110", "Utilities", Expense, "6000", RequiresBranch: true),
        new("6120", "Licences and PPB fees", Expense, "6000", RequiresBranch: true),
        new("6130", "Bank and M-Pesa charges", Expense, "6000", RequiresBranch: true, Role: PostingRoles.BankCharges),
        new("6140", "Transport", Expense, "6000", RequiresBranch: true),
        new("6150", "Repairs and maintenance", Expense, "6000", RequiresBranch: true),
        new("6160", "Depreciation", Expense, "6000", RequiresBranch: true, Role: PostingRoles.Depreciation),
        new("6170", "Salaries and wages", Expense, "6000", RequiresBranch: true),
        new("6900", "Sundry expenses", Expense, "6000", RequiresBranch: true)
    ];
}
