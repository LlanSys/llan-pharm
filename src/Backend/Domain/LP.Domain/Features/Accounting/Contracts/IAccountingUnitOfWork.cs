using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Repositories;

namespace LP.Domain.Features.Accounting.Contracts;

public interface IAccountingUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<AccountingBook> Books
    {
        get;
    }

    IRepository<LedgerAccount> Accounts
    {
        get;
    }

    IRepository<FiscalYear> FiscalYears
    {
        get;
    }

    IRepository<FiscalPeriod> Periods
    {
        get;
    }

    IRepository<PeriodEvent> PeriodEvents
    {
        get;
    }

    IRepository<Journal> Journals
    {
        get;
    }

    IRepository<JournalLine> JournalLines
    {
        get;
    }

    IRepository<PostingRoleMapping> PostingRoles
    {
        get;
    }

    IRepository<StockPostingItem> StockPostings
    {
        get;
    }

    IRepository<StockPostingLine> StockPostingLines
    {
        get;
    }

    IRepository<ProductValuation> ProductValuations
    {
        get;
    }

    IRepository<StockTransitLot> TransitLots
    {
        get;
    }

    IRepository<StockWriteDown> WriteDowns
    {
        get;
    }

    IRepository<StockFeedCursor> StockFeedCursors
    {
        get;
    }

    IRepository<TaxCode> TaxCodes
    {
        get;
    }

    IRepository<TaxRate> TaxRates
    {
        get;
    }

    IRepository<ProductTaxClass> ProductTaxClasses
    {
        get;
    }

    IRepository<VatSettlement> VatSettlements
    {
        get;
    }

    IRepository<VatAdjustment> VatAdjustments
    {
        get;
    }

    IRepository<Supplier> Suppliers
    {
        get;
    }

    IRepository<SupplierDocument> SupplierDocuments
    {
        get;
    }

    IRepository<SupplierDocumentLine> SupplierDocumentLines
    {
        get;
    }

    IRepository<SupplierPayment> SupplierPayments
    {
        get;
    }

    IRepository<SupplierAllocation> SupplierAllocations
    {
        get;
    }

    IRepository<CashAccount> CashAccounts
    {
        get;
    }

    IRepository<BankStatement> BankStatements
    {
        get;
    }

    IRepository<BankStatementLine> BankStatementLines
    {
        get;
    }

    IRepository<BankMatch> BankMatches
    {
        get;
    }

    IRepository<BankMatchItem> BankMatchItems
    {
        get;
    }

    IRepository<CashTransaction> CashTransactions
    {
        get;
    }

    IRepository<Customer> Customers
    {
        get;
    }

    IRepository<CustomerDocument> CustomerDocuments
    {
        get;
    }

    IRepository<CustomerReceipt> CustomerReceipts
    {
        get;
    }

    IRepository<CustomerAllocation> CustomerAllocations
    {
        get;
    }

    IRepository<SourcePosting> SourcePostings
    {
        get;
    }

    IRepository<AssetCategory> AssetCategories
    {
        get;
    }

    IRepository<FixedAsset> FixedAssets
    {
        get;
    }

    IRepository<DepreciationRun> DepreciationRuns
    {
        get;
    }

    IRepository<DepreciationCharge> DepreciationCharges
    {
        get;
    }

    IRepository<AssetDisposal> AssetDisposals
    {
        get;
    }

    /// <summary>
    /// Serializes stock valuation of the tenant inside the current transaction: queue intake and processing, and
    /// write-downs. Take it before any book lock.
    /// </summary>
    Task LockStockValuationAsync(CancellationToken cancellationToken);

    /// <summary>Serializes ledger writes of one book (journal numbering, period changes) inside the current transaction.</summary>
    Task LockBookAsync(Guid bookId, CancellationToken cancellationToken);
}
