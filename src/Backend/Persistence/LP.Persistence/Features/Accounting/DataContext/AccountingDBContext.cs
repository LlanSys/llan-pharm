using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Shared.Contracts.Common;
using LP.Persistence.Common;
using Microsoft.EntityFrameworkCore;

namespace LP.Persistence.Features.Accounting.DataContext;

public class AccountingDBContext(DbContextOptions options, TimeProvider clock,
    ICurrentTenantProvider tenant, ICurrentActorProvider actor) : DbContext(options), ITenantFilteredDBContext
{
    public Guid CurrentTenantId => tenant.TenantId;
    public DbSet<AccountingBook> Books => Set<AccountingBook>();
    public DbSet<LedgerAccount> Accounts => Set<LedgerAccount>();
    public DbSet<FiscalYear> FiscalYears => Set<FiscalYear>();
    public DbSet<FiscalPeriod> Periods => Set<FiscalPeriod>();
    public DbSet<PeriodEvent> PeriodEvents => Set<PeriodEvent>();
    public DbSet<Journal> Journals => Set<Journal>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<PostingRoleMapping> PostingRoles => Set<PostingRoleMapping>();
    public DbSet<StockPostingItem> StockPostings => Set<StockPostingItem>();
    public DbSet<StockPostingLine> StockPostingLines => Set<StockPostingLine>();
    public DbSet<ProductValuation> ProductValuations => Set<ProductValuation>();
    public DbSet<StockTransitLot> TransitLots => Set<StockTransitLot>();
    public DbSet<StockWriteDown> WriteDowns => Set<StockWriteDown>();
    public DbSet<StockFeedCursor> StockFeedCursors => Set<StockFeedCursor>();
    public DbSet<TaxCode> TaxCodes => Set<TaxCode>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    public DbSet<ProductTaxClass> ProductTaxClasses => Set<ProductTaxClass>();
    public DbSet<VatSettlement> VatSettlements => Set<VatSettlement>();
    public DbSet<VatAdjustment> VatAdjustments => Set<VatAdjustment>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierDocument> SupplierDocuments => Set<SupplierDocument>();
    public DbSet<SupplierDocumentLine> SupplierDocumentLines => Set<SupplierDocumentLine>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    public DbSet<SupplierAllocation> SupplierAllocations => Set<SupplierAllocation>();
    public DbSet<CashAccount> CashAccounts => Set<CashAccount>();
    public DbSet<BankStatement> BankStatements => Set<BankStatement>();
    public DbSet<BankStatementLine> BankStatementLines => Set<BankStatementLine>();
    public DbSet<BankMatch> BankMatches => Set<BankMatch>();
    public DbSet<BankMatchItem> BankMatchItems => Set<BankMatchItem>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerDocument> CustomerDocuments => Set<CustomerDocument>();
    public DbSet<CustomerReceipt> CustomerReceipts => Set<CustomerReceipt>();
    public DbSet<CustomerAllocation> CustomerAllocations => Set<CustomerAllocation>();
    public DbSet<SourcePosting> SourcePostings => Set<SourcePosting>();
    public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();
    public DbSet<FixedAsset> FixedAssets => Set<FixedAsset>();
    public DbSet<DepreciationRun> DepreciationRuns => Set<DepreciationRun>();
    public DbSet<DepreciationCharge> DepreciationCharges => Set<DepreciationCharge>();
    public DbSet<AssetDisposal> AssetDisposals => Set<AssetDisposal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AccountingDBContext).Assembly,
            type => type.Namespace == "LP.Persistence.Features.Accounting.EntityConfigurations");

        DBContextHelper.ApplyStandardModelConventions(modelBuilder, this);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        throw new NotSupportedException("Use asynchronous tenant-scoped persistence.");
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        DBContextHelper.EnforceTenantOwnership(ChangeTracker, CurrentTenantId);
        DBContextHelper.StampPostgreSqlConcurrency(this);
        DBContextHelper.UpdateAuditAndSoftDelete(ChangeTracker, actor.ActorId, CurrentTenantId, clock.GetUtcNow());
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
