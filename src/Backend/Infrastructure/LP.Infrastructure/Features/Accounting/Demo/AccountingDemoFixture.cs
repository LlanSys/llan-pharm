using LP.Application.Features.Accounting.Ledger;
using LP.Application.Features.Accounting.Stock;
using LP.Application.Features.Accounting.Tax;
using LP.Application.Features.ControlPlane.Demo;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Operations.Contracts;
using LP.Domain.Shared.Contracts.Common;
using LP.Infrastructure.Features.Operations.Demo;
using LP.Persistence.Features.Accounting;
using LP.Persistence.Features.Accounting.DataContext;
using LP.SharedKernel.Features.ControlPlane.Demo;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LP.Infrastructure.Features.Accounting.Demo;

/// <summary>
/// Rebuilds the demo workspace's books from nothing: the pharmacy chart, this year's periods, a posted opening balance, two posted
/// branch journals and one draft waiting for a second person. The demo stock is then valued and posted through the real posting
/// queue, and a draft write-down waits for a second person. The Kenya VAT codes are applied and every demo product is classified
/// (medicines exempt, other goods standard-rated; illustrative only). Every figure is fictional. Runs after <see cref="OperationsDemoFixture"/>.
/// </summary>
internal sealed class AccountingDemoFixture(AccountingDBContext context, IOperationsDirectory directory, ICurrentTenantProvider tenant,
    TimeProvider clock, ISender sender) : IDemoFixture
{
    private const string Poster = "demo-finance-manager";

    public int Version => 3;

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
                (account["1510"], west, 640_000m, 0m), (account["1520"], river, 280_000m, 0m), (account["1590"], west, 0m, 96_000m),
                (account["2400"], null, 0m, 118_000m), (account["3100"], null, 0m, 2_000_000m), (account["3900"], null, 0m, 613_000m));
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
        var expiring = await context.Set<ProductValuation>()
            .FirstOrDefaultAsync(item => item.LegalOwnerId == owner.Id && item.Product.StartsWith("DEMO-ORS") && item.Quantity > 0, cancellationToken)
            .ConfigureAwait(false);

        if (expiring is not null)
        {
            context.Add(new StockWriteDown(book.Id, owner.Id, branches[1].Id, expiring.ProductId, expiring.Product, 450m, today,
                "Sachets expiring within two months; supplier will not take them back (fictional)", "demo-accountant") { TenantId = tenant.TenantId });
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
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
