using LP.Application.Features.Accounting.Assets;
using LP.Application.Features.Accounting.Ledger;
using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Receivables;
using LP.Application.Features.Accounting.Stock;
using LP.Application.Features.Accounting.Tax;
using LP.Application.Features.ControlPlane.Demo;
using LP.Domain.Features.Accounting.Assets;
using LP.Domain.Features.Accounting.Assets.Entities;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.Infrastructure.Features.Operations.Demo;
using LP.Persistence.Features.Accounting;
using LP.Persistence.Features.Accounting.DataContext;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using LP.SharedKernel.Features.ControlPlane.Demo;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LP.Infrastructure.Features.Accounting.Demo;

/// <summary>
/// Rebuilds the demo workspace's books from nothing: the pharmacy chart, this year's periods, a posted opening balance, two posted
/// branch journals and one draft waiting for a second person. The demo stock is then valued and posted through the real posting
/// queue, and a draft write-down waits for a second person. The Kenya VAT codes are applied and every demo product is classified
/// (medicines exempt, other goods standard-rated; illustrative only). A cash sale and a scheme sale with a patient co-pay go through the
/// sales contract, and a scheme receipt waits for a second person. Two fixed assets
/// depreciate and a third waits for approval. Every figure is fictional. Runs after <see cref="OperationsDemoFixture"/>.
/// </summary>
internal sealed class AccountingDemoFixture(AccountingDBContext context, IOperationsDirectory directory, ICurrentTenantProvider tenant,
    TimeProvider clock, ISender sender) : IDemoFixture
{
    private const string Poster = "demo-finance-manager";

    public int Version => 5;

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        if (tenant.TenantId != DemoWorkspace.TenantId)
        {
            throw new InvalidOperationException("Demo fixtures cannot target a customer workspace.");
        }

        var owners = await directory.ListLegalOwnersAsync(cancellationToken).ConfigureAwait(false);
        var owner = owners.FirstOrDefault(item => item.Code == OperationsDemoFixture.OwnerCode)
            ?? throw new InvalidOperationException("The demo legal owner is missing.");

        var branches = (await directory.ListBranchesAsync(owner.Id, cancellationToken).ConfigureAwait(false))
            .Where(branch => branch.IsActive).OrderBy(branch => branch.Code).ToArray();

        if (branches.Length < 2)
        {
            throw new InvalidOperationException("The demo legal owner needs two active branches.");
        }

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            // One transaction, so the deferred balance check sees whole journals removed rather than journals without lines.
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            // The stock posting worker runs every minute; holding its lock keeps a run from interleaving with the rebuild.
            await AccountingUnitOfWork.LockStockValuationAsync(context, cancellationToken).ConfigureAwait(false);
            await context.Set<AssetDisposal>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<DepreciationCharge>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<DepreciationRun>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<FixedAsset>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<AssetCategory>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<BankMatchItem>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<BankMatch>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CashTransaction>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<BankStatementLine>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<BankStatement>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CashAccount>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<SupplierAllocation>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<SupplierPayment>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            // Credit notes and refunds point at the rows they correct, so those go first.
            await context.Set<SupplierDocumentLine>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<SupplierDocument>().Where(item => item.OriginalDocumentId != null).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<SupplierDocument>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<Supplier>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CustomerAllocation>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CustomerReceipt>().Where(item => item.RefundOfId != null).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CustomerReceipt>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CustomerDocument>().Where(item => item.OriginalDocumentId != null).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<CustomerDocument>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<Customer>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<SourcePosting>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<VatAdjustment>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<VatSettlement>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<ProductTaxClass>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<TaxRate>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<TaxCode>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<StockWriteDown>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<StockPostingLine>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<StockPostingItem>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<ProductValuation>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<StockTransitLot>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<StockFeedCursor>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<PeriodEvent>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            // A closed year points at its closing journal, and journals point at periods of the year.
            await context.Set<FiscalYear>().Where(item => item.ClosingJournalId != null)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.ClosingJournalId, (Guid?)null), cancellationToken).ConfigureAwait(false);
            await context.Set<JournalLine>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<Journal>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<PostingRoleMapping>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<FiscalPeriod>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<FiscalYear>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<LedgerAccount>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            await context.Set<AccountingBook>().ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);

            var setup = LedgerSetup.Create(tenant.TenantId, owner.Id, "MWANGAZA", owner.Name, owner.Currency, today.Year, Poster);
            context.AddRange(setup.Book);
            context.AddRange(setup.Accounts);
            context.AddRange(setup.Roles);
            context.Add(setup.Year);
            context.AddRange(setup.Periods);
            var account = setup.Accounts.ToDictionary(item => item.Code, item => item.Id);
            var (west, river) = (branches[0].Id, branches[1].Id);

            var opening = Draft(setup, JournalSources.Opening, new DateOnly(today.Year, 1, 1), "Opening balances from the prior system (fictional)",
                (account["1130"], null, 1_850_000m, 0m), (account["1110"], west, 35_000m, 0m), (account["1110"], river, 22_000m, 0m),
                (account["1510"], west, 640_000m, 0m), (account["1520"], river, 280_000m, 0m), (account["1530"], west, 78_000m, 0m), (account["1590"], west, 0m, 96_000m),
                (account["2400"], null, 0m, 118_000m), (account["3100"], null, 0m, 2_000_000m), (account["3900"], null, 0m, 691_000m));

            var rent = Draft(setup, JournalSources.Manual, today, "Monthly branch rent paid by bank transfer",
                (account["6100"], west, 85_000m, 0m), (account["6100"], river, 60_000m, 0m), (account["1130"], null, 0m, 145_000m));

            var licence = Draft(setup, JournalSources.Manual, today, "Annual premises licence fees",
                (account["6120"], west, 15_000m, 0m), (account["6120"], river, 15_000m, 0m), (account["1130"], null, 0m, 30_000m));

            var waiting = Draft(setup, JournalSources.Manual, today, "Accrue electricity for the month (awaiting approval)",
                (account["6110"], west, 12_400m, 0m), (account["6110"], river, 9_800m, 0m), (account["2400"], null, 0m, 22_200m));

            foreach (var journal in new[] { opening, rent, licence })
            {
                var period = setup.Periods.Single(item => item.Contains(journal.TransactionDate));
                journal.Post(setup.Book.TakeJournalNumber(Poster, now), period, journal.TransactionDate, false, Poster, now);
            }

            context.AddRange(opening, rent, licence, waiting);
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }).ConfigureAwait(false);

        // The demo stock enters the ledger the way every workspace's stock does: through the posting queue.
        var run = await sender.Send(new ProcessStockPostingsCommand(), cancellationToken).ConfigureAwait(false);

        if (!run.IsSuccess)
        {
            throw new InvalidOperationException("The demo stock postings could not run.");
        }

        var book = await context.Set<AccountingBook>().SingleAsync(item => item.LegalOwnerId == owner.Id, cancellationToken).ConfigureAwait(false);
        await ClassifyProductsAsync(book, cancellationToken).ConfigureAwait(false);
        await SellAsync(book, branches[0].Id, today, now, cancellationToken).ConfigureAwait(false);
        await RegisterAssetsAsync(book, branches[0].Id, branches[1].Id, today.Year, now, cancellationToken).ConfigureAwait(false);
        var expiring = await context.Set<ProductValuation>()
            .FirstOrDefaultAsync(item => item.LegalOwnerId == owner.Id && item.Product.StartsWith("DEMO-ORS") && item.Quantity > 0, cancellationToken)
            .ConfigureAwait(false);

        if (expiring is not null)
        {
            context.Add(new StockWriteDown(book.Id, owner.Id, branches[1].Id, expiring.ProductId, expiring.Product, 450m, today,
                "Sachets expiring within two months; supplier will not take them back (fictional)", "demo-accountant")
            {
                TenantId = tenant.TenantId
            });

            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Two sales of a professional service, so nothing leaves stock that Operations does not know about, with the receivables they
    /// create. Real sales arrive the same way once the sales module is built.
    /// </summary>
    private async Task SellAsync(AccountingBook book, Guid branchId, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var account = await context.Set<LedgerAccount>().Where(item => item.BookId == book.Id)
            .ToDictionaryAsync(item => item.Code, item => item.Id, cancellationToken).ConfigureAwait(false);

        var exempt = await context.Set<TaxCode>().Where(code => code.BookId == book.Id && code.Code == "EXEMPT").Select(code => code.Id)
            .SingleAsync(cancellationToken).ConfigureAwait(false);

        var scheme = new Customer(book.Id, "DEMO-SCHEME", CustomerKind.Scheme, "Demo Medical Scheme (fictional)", null, 30, null, account["1220"],
            "demo-accountant")
        {
            TenantId = tenant.TenantId
        };

        var clinic = new Customer(book.Id, "DEMO-CLINIC", CustomerKind.Credit, "Demo Community Clinic (fictional)", null, 14, 50_000m, account["1210"],
            "demo-accountant")
        {
            TenantId = tenant.TenantId
        };

        context.AddRange(scheme, clinic);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        SalePosting Sale(string key, decimal amount, SaleTender[] tenders, SaleCharge[] charges)
        {
            return new SalePosting(book.LegalOwnerId, branchId, key, key, today, now, [new SaleLine("Dispensing service", true, amount, exempt, 0m, 0m)],
                tenders, charges);
        }

        SalePosting[] sales =
        [
            Sale("DEMO-SALE-1", 1_200m, [new SaleTender(SaleTenderMethod.Cash, 700m), new SaleTender(SaleTenderMethod.Card, 500m)], []),
            Sale("DEMO-SALE-2", 4_500m, [new SaleTender(SaleTenderMethod.MpesaTill, 500m)], [new SaleCharge(scheme.Id, 4_000m)]),
            Sale("DEMO-SALE-3", 2_800m, [], [new SaleCharge(clinic.Id, 2_800m)])
        ];

        foreach (var sale in sales)
        {
            if (!(await sender.Send(new SubmitSaleCommand(sale), cancellationToken).ConfigureAwait(false)).IsSuccess)
            {
                throw new InvalidOperationException("The demo sales could not be recorded.");
            }
        }

        var invoice = await context.Set<CustomerDocument>().Where(item => item.CustomerId == scheme.Id).Select(item => item.Id)
            .SingleAsync(cancellationToken).ConfigureAwait(false);

        var receipt = await sender.Send(new CreateCustomerReceiptCommand(new CreateCustomerReceiptRequest(book.Id, scheme.Id,
            nameof(CustomerReceiptKind.Receipt), account["1130"], null, today, "DEMO-EFT-1", 2_500m, [new ReceiptAllocationRequest(invoice, 2_500m)])),
            cancellationToken).ConfigureAwait(false);

        if (!receipt.IsSuccess)
        {
            throw new InvalidOperationException("The demo receipt could not be prepared.");
        }
    }

    /// <summary>
    /// The assets behind the opening balances: two in use, depreciated for every month of this year that has ended, and one waiting for a
    /// second person.
    /// </summary>
    private async Task RegisterAssetsAsync(AccountingBook book, Guid west, Guid river, int year, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!(await sender.Send(new ApplyAssetCategoryTemplateCommand(book.Id), cancellationToken).ConfigureAwait(false)).IsSuccess)
        {
            throw new InvalidOperationException("The demo asset categories could not be added.");
        }

        var categories = await context.Set<AssetCategory>().Where(item => item.BookId == book.Id)
            .Join(context.Set<LedgerAccount>(), item => item.AssetAccountId, account => account.Id, (item, account) => new { account.Code, Category = item })
            .ToDictionaryAsync(item => item.Code, item => item.Category, cancellationToken).ConfigureAwait(false);

        var closed = new DateOnly(year - 1, 12, 31);

        FixedAsset Asset(string category, Guid branch, string code, string name, DateOnly acquired, decimal cost, int life, decimal opening)
        {
            return new FixedAsset(book.Id, categories[category], branch, code,
                new AssetDetails(name, null, "Prior system (fictional)", acquired, acquired, cost, 0m, life, opening, closed), "demo-accountant")
            {
                TenantId = tenant.TenantId
            };
        }

        var shelving = Asset("1510", west, "DEMO-FIT-1", "Dispensary shelving and counters (fictional)", new DateOnly(year - 1, 1, 5), 640_000m, 80, 96_000m);
        var fridge = Asset("1520", river, "DEMO-COLD-1", "Vaccine refrigerator (fictional)", new DateOnly(year - 1, 12, 20), 280_000m, 84, 0m);
        var till = Asset("1530", west, "DEMO-IT-1", "Till computer and receipt printer (fictional)", new DateOnly(year - 1, 12, 22), 78_000m, 36, 0m);
        shelving.Approve(Poster, now);
        fridge.Approve(Poster, now);
        context.AddRange(shelving, fridge, till);
        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (!(await sender.Send(new RunDepreciationCommand(book.Id), cancellationToken).ConfigureAwait(false)).IsSuccess)
        {
            throw new InvalidOperationException("The demo depreciation could not post.");
        }
    }

    private async Task ClassifyProductsAsync(AccountingBook book, CancellationToken cancellationToken)
    {
        var template = await sender.Send(new ApplyKenyaTaxTemplateCommand(book.Id), cancellationToken).ConfigureAwait(false);

        if (!template.IsSuccess)
        {
            throw new InvalidOperationException("The demo tax codes could not be applied.");
        }

        var codes = await context.Set<TaxCode>().Where(code => code.BookId == book.Id).ToDictionaryAsync(code => code.Code, code => code.Id,
            cancellationToken).ConfigureAwait(false);

        var products = await directory.ListProductsAsync(cancellationToken).ConfigureAwait(false);

        foreach (var product in products)
        {
            var medicine = product.Category == "Medicine";
            context.Add(new ProductTaxClass(book.Id, product.Id, $"{product.Sku} {product.Name}", codes[medicine ? "EXEMPT" : "VAT16"],
                KenyaTaxTemplate.EffectiveFrom, new EtimsItemFields(null, null, null, null, null), "demo-accountant")
            {
                TenantId = tenant.TenantId
            });
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    private Journal Draft(LedgerSetup setup, string kind, DateOnly date, string narration,
        params (Guid Account, Guid? Branch, decimal Debit, decimal Credit)[] lines)
    {
        var journal = new Journal(setup.Book.Id, kind, null, date, false, narration, "demo-accountant") { TenantId = tenant.TenantId };

        foreach (var line in lines)
        {
            journal.AddLine(line.Account, line.Branch, line.Debit, line.Credit, null);
        }

        return journal;
    }
}
