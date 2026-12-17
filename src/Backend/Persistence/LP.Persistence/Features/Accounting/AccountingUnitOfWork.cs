using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Contracts;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Persistence.Common;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Accounting.DataContext;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LP.Persistence.Features.Accounting;

public sealed class AccountingUnitOfWork(AccountingDBContext db, IPublisher publisher,
    ILogger<AccountingUnitOfWork> logger, TimeProvider clock)
    : BaseUnitOfWork<AccountingDBContext>(db, publisher, logger, clock), IAccountingUnitOfWork
{
    public IRepository<AccountingBook> Books { get; } = new Repository<AccountingBook>(db);
    public IRepository<LedgerAccount> Accounts { get; } = new Repository<LedgerAccount>(db);
    public IRepository<FiscalYear> FiscalYears { get; } = new Repository<FiscalYear>(db);
    public IRepository<FiscalPeriod> Periods { get; } = new Repository<FiscalPeriod>(db);
    public IRepository<PeriodEvent> PeriodEvents { get; } = new Repository<PeriodEvent>(db);
    public IRepository<Journal> Journals { get; } = new Repository<Journal>(db);
    public IRepository<JournalLine> JournalLines { get; } = new Repository<JournalLine>(db);
    public IRepository<PostingRoleMapping> PostingRoles { get; } = new Repository<PostingRoleMapping>(db);
    public IRepository<StockPostingItem> StockPostings { get; } = new Repository<StockPostingItem>(db);
    public IRepository<StockPostingLine> StockPostingLines { get; } = new Repository<StockPostingLine>(db);
    public IRepository<ProductValuation> ProductValuations { get; } = new Repository<ProductValuation>(db);
    public IRepository<StockTransitLot> TransitLots { get; } = new Repository<StockTransitLot>(db);
    public IRepository<StockWriteDown> WriteDowns { get; } = new Repository<StockWriteDown>(db);
    public IRepository<StockFeedCursor> StockFeedCursors { get; } = new Repository<StockFeedCursor>(db);
    public IRepository<TaxCode> TaxCodes { get; } = new Repository<TaxCode>(db);
    public IRepository<TaxRate> TaxRates { get; } = new Repository<TaxRate>(db);
    public IRepository<ProductTaxClass> ProductTaxClasses { get; } = new Repository<ProductTaxClass>(db);
    public IRepository<VatSettlement> VatSettlements { get; } = new Repository<VatSettlement>(db);
    public IRepository<VatAdjustment> VatAdjustments { get; } = new Repository<VatAdjustment>(db);
    public IRepository<Supplier> Suppliers { get; } = new Repository<Supplier>(db);
    public IRepository<SupplierDocument> SupplierDocuments { get; } = new Repository<SupplierDocument>(db);
    public IRepository<SupplierDocumentLine> SupplierDocumentLines { get; } = new Repository<SupplierDocumentLine>(db);
    public IRepository<SupplierPayment> SupplierPayments { get; } = new Repository<SupplierPayment>(db);
    public IRepository<SupplierAllocation> SupplierAllocations { get; } = new Repository<SupplierAllocation>(db);
    public IRepository<CashAccount> CashAccounts { get; } = new Repository<CashAccount>(db);
    public IRepository<BankStatement> BankStatements { get; } = new Repository<BankStatement>(db);
    public IRepository<BankStatementLine> BankStatementLines { get; } = new Repository<BankStatementLine>(db);
    public IRepository<BankMatch> BankMatches { get; } = new Repository<BankMatch>(db);
    public IRepository<BankMatchItem> BankMatchItems { get; } = new Repository<BankMatchItem>(db);
    public IRepository<CashTransaction> CashTransactions { get; } = new Repository<CashTransaction>(db);
    public IRepository<Customer> Customers { get; } = new Repository<Customer>(db);
    public IRepository<CustomerDocument> CustomerDocuments { get; } = new Repository<CustomerDocument>(db);
    public IRepository<CustomerReceipt> CustomerReceipts { get; } = new Repository<CustomerReceipt>(db);
    public IRepository<CustomerAllocation> CustomerAllocations { get; } = new Repository<CustomerAllocation>(db);
    public IRepository<SourcePosting> SourcePostings { get; } = new Repository<SourcePosting>(db);
    public IRepository<AssetCategory> AssetCategories { get; } = new Repository<AssetCategory>(db);
    public IRepository<FixedAsset> FixedAssets { get; } = new Repository<FixedAsset>(db);
    public IRepository<DepreciationRun> DepreciationRuns { get; } = new Repository<DepreciationRun>(db);
    public IRepository<DepreciationCharge> DepreciationCharges { get; } = new Repository<DepreciationCharge>(db);
    public IRepository<AssetDisposal> AssetDisposals { get; } = new Repository<AssetDisposal>(db);

    public Task LockStockValuationAsync(CancellationToken cancellationToken)
    {
        return LockStockValuationAsync(db, cancellationToken);
    }

    /// <summary>
    /// Takes the workspace's stock-valuation lock inside the context's open transaction. Anything that rewrites the stock queue
    /// outside this unit of work (the demo reset) takes it too, so it never interleaves with a posting run.
    /// </summary>
    public static Task LockStockValuationAsync(AccountingDBContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return LockAsync(context, $"LP:Accounting:{context.CurrentTenantId:D}:stock-valuation", cancellationToken);
    }

    public Task LockBookAsync(Guid bookId, CancellationToken cancellationToken)
    {
        // A transaction-owned lock per tenant and book keeps journal numbers gapless and period changes serialized.
        return LockAsync(db, $"LP:Accounting:{db.CurrentTenantId:D}:{bookId:D}", cancellationToken);
    }

    private static async Task LockAsync(AccountingDBContext context, string name, CancellationToken cancellationToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(name));
        var key = BinaryPrimitives.ReadInt64LittleEndian(bytes);
        await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({key})", cancellationToken).ConfigureAwait(false);
    }
}
