using LP.Application.Features.Accounting.Posting;
using LP.Application.Features.Accounting.Receivables;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.Domain.Features.Accounting.Stock.Entities;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// The sales and settlement contracts. An occurrence is first recorded whole, then posted in its own transaction, so a refusal
/// never loses it. A sale posts two journals: revenue, VAT and how it was paid from here, and its stock cost at moving average
/// from the stock posting queue, in order with every other movement of the product. Each posts once per sale key.
/// </summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<SubmitSaleCommand, AppResponse<Guid>>,
    IRequestHandler<SubmitSettlementCommand, AppResponse<Guid>>
{
    private const string NoBooksReason = "This legal owner has no set of books. Create its books to post its sales and settlements.";

    public Task<AppResponse<Guid>> Handle(SubmitSaleCommand request, CancellationToken ct)
    {
        var sale = request.Sale;
        var returned = sale.ReturnOfSaleKey is not null;
        var posting = new SourcePosting(sale.LegalOwnerId, returned ? JournalSources.SaleReturn : JournalSources.Sale, sale.SaleKey,
            sale.ReturnOfSaleKey, sale.Reference, sale.TransactionDate, sale.RecordedAt.ToUniversalTime(),
            sale.Lines.Sum(line => line.NetAmount + line.TaxAmount), SourcePayload.Write(sale), Actor)
        {
            TenantId = tenant.TenantId
        };

        return ReceiveAsync(posting, CostItem(sale, posting), ct);
    }

    public Task<AppResponse<Guid>> Handle(SubmitSettlementCommand request, CancellationToken ct)
    {
        var settlement = request.Settlement;
        return ReceiveAsync(new SourcePosting(settlement.LegalOwnerId, JournalSources.ProviderSettlement, settlement.SettlementKey, null,
            settlement.Reference, settlement.TransactionDate, settlement.RecordedAt.ToUniversalTime(),
            settlement.Lines.Sum(line => line.GrossAmount), SourcePayload.Write(settlement), Actor)
        {
            TenantId = tenant.TenantId
        }, null, ct);
    }

    public async Task<AppResponse<LedgerPage<SourcePostingResponse>>> Handle(GetSourcePostingsQuery request, CancellationToken ct)
    {
        var book = await BookAsync(request.BookId, ct).ConfigureAwait(false);

        if (book is null)
        {
            return AppResponses.Failure<LedgerPage<SourcePostingResponse>>("Set of books not found.");
        }

        var open = request.Status == SourcePostingStatuses.Open;
        var status = open ? default : Enum.Parse<SourcePostingStatus>(request.Status);
        var rows = await unit.SourcePostings.ListAsync(query => query
            .Where(item => item.LegalOwnerId == book.LegalOwnerId && (open ? item.Status != SourcePostingStatus.Posted : item.Status == status))
            .OrderByDescending(item => item.RecordedAt).ThenBy(item => item.Id)
            .Skip(request.Page * PageSize).Take(PageSize + 1)
            .Select(item => new SourcePostingResponse(item.Id, item.Kind, item.Reference, item.TransactionDate, item.RecordedAt, item.Total,
                item.Status.ToString(), item.StatusReason, item.Attempts, item.LastAttemptAt, item.JournalId)), ct).ConfigureAwait(false);

        return AppResponses.Success(new LedgerPage<SourcePostingResponse>(rows.Take(PageSize).ToArray(), rows.Count > PageSize));
    }

    public async Task<AppResponse<SourcePostingRunResponse>> Handle(ProcessSourcePostingsCommand request, CancellationToken ct)
    {
        // A run takes the items tried longest ago, so a backlog the ledger keeps refusing never holds up the rest. It works them
        // oldest first, so a return follows its sale.
        var open = await unit.SourcePostings.ListAsync(query => query.Where(item => item.Status != SourcePostingStatus.Posted)
            .OrderBy(item => item.LastAttemptAt != null).ThenBy(item => item.LastAttemptAt).ThenBy(item => item.RecordedAt).Take(ItemsPerRun)
            .Select(item => new { item.Id, item.RecordedAt }), ct).ConfigureAwait(false);

        int posted = 0, failed = 0;

        foreach (var id in open.OrderBy(item => item.RecordedAt).ThenBy(item => item.Id).Select(item => item.Id))
        {
            if (await PostSourceAsync(id, ct).ConfigureAwait(false) == SourcePostingStatus.Posted)
            {
                posted++;
            }
            else
            {
                failed++;
            }
        }

        return AppResponses.Success(new SourcePostingRunResponse(posted, failed));
    }

    /// <summary>Records an occurrence once, with its stock cost item, then tries to post it. Changed content under a used key is refused.</summary>
    private async Task<AppResponse<Guid>> ReceiveAsync(SourcePosting posting, StockPostingItem? cost, CancellationToken ct)
    {
        var (known, conflict) = await unit.ExecuteInTransactionAsync(async () =>
        {
            // The stock lock also keeps two copies of one occurrence arriving together from both being recorded.
            await unit.LockStockValuationAsync(ct).ConfigureAwait(false);
            var existing = await unit.SourcePostings.FirstOrDefaultAsync(item => item.Kind == posting.Kind && item.SourceKey == posting.SourceKey, ct)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                return (existing.Id, !string.Equals(existing.Payload, posting.Payload, StringComparison.Ordinal));
            }

            await unit.SourcePostings.CreateAsync(posting, ct).ConfigureAwait(false);

            if (cost is not null)
            {
                await unit.StockPostings.CreateAsync(cost, ct).ConfigureAwait(false);
            }

            return (posting.Id, false);
        }, ct).ConfigureAwait(false);

        if (conflict)
        {
            return Fail("This source occurrence was already recorded with different content.");
        }

        await PostSourceAsync(known, ct).ConfigureAwait(false);
        return AppResponses.Success(known);
    }

    /// <summary>
    /// Posts one recorded occurrence. Every check comes before the first change, so a refusal leaves only the reason behind.
    /// </summary>
    private async Task<SourcePostingStatus> PostSourceAsync(Guid id, CancellationToken ct)
    {
        return await unit.ExecuteInTransactionAsync(async () =>
        {
            var owner = await unit.SourcePostings.FirstOrDefaultAsync(query => query.Where(item => item.Id == id)
                .Select(item => (Guid?)item.LegalOwnerId), ct).ConfigureAwait(false);

            var located = await unit.Books.FirstOrDefaultAsync(item => item.LegalOwnerId == owner, ct).ConfigureAwait(false);

            if (located is not null)
            {
                await unit.LockBookAsync(located.Id, ct).ConfigureAwait(false);
            }

            // Read past anything tracked: another process may have posted it before the lock was taken.
            var current = await unit.SourcePostings.FirstOrDefaultAsync(item => item.Id == id, ct).ConfigureAwait(false);

            if (current is null or { IsOpen: false })
            {
                return SourcePostingStatus.Posted;
            }

            var posting = (await unit.SourcePostings.FindByIdAsync(id, ct).ConfigureAwait(false))!;

            if (located is null)
            {
                posting.MarkFailed(NoBooksReason, Actor, Now);
                return posting.Status;
            }

            var book = (await BookAsync(located.Id, ct).ConfigureAwait(false))!;
            var (journalId, error) = posting.Kind == JournalSources.ProviderSettlement
                ? await PostSettlementAsync(book, SourcePayload.Read<SettlementPosting>(posting.Payload), ct).ConfigureAwait(false)
                : await PostSaleAsync(book, posting, SourcePayload.Read<SalePosting>(posting.Payload), ct).ConfigureAwait(false);

            if (error is null)
            {
                posting.MarkPosted(journalId, Actor, Now);
            }
            else
            {
                posting.MarkFailed(error, Actor, Now);
            }

            return posting.Status;
        }, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Dr each tender and each customer's share, Cr sales by tax class and VAT output; a return posts the opposite sides. Each share
    /// then becomes the customer's invoice, or a credit note that settles the original invoice first.
    /// </summary>
    private async Task<(Guid? JournalId, string? Error)> PostSaleAsync(AccountingBook book, SourcePosting posting, SalePosting sale, CancellationToken ct)
    {
        var isReturn = posting.OriginalKey is not null;
        var customerIds = sale.Charges.Select(charge => charge.CustomerId).ToArray();
        var customers = (await unit.Customers.ListAsync(query => query.Where(item => item.BookId == book.Id && customerIds.Contains(item.Id)), ct)
            .ConfigureAwait(false)).ToDictionary(item => item.Id);

        if (customers.Count != customerIds.Length)
        {
            return (null, "A customer charged on this sale has no account in this set of books.");
        }

        var taxDate = sale.TransactionDate;
        var invoices = new Dictionary<Guid, CustomerDocument>();
        var open = new Dictionary<Guid, decimal>();

        if (isReturn)
        {
            var original = await unit.SourcePostings.FirstOrDefaultAsync(item => item.Kind == JournalSources.Sale && item.SourceKey == posting.OriginalKey
                && item.LegalOwnerId == posting.LegalOwnerId, ct).ConfigureAwait(false);

            if (original is null or { IsOpen: true })
            {
                return (null, "The sale this return corrects is not in the ledger yet. The return posts after it.");
            }

            if (sale.TransactionDate < original.TransactionDate)
            {
                return (null, $"The return is dated before its sale ({original.TransactionDate:yyyy-MM-dd}).");
            }

            var earlier = (await unit.SourcePostings.ListAsync(query => query.Where(item => item.Kind == JournalSources.SaleReturn
                && item.OriginalKey == posting.OriginalKey && item.Status == SourcePostingStatus.Posted).Select(item => item.Total), ct)
                .ConfigureAwait(false)).Sum();

            if (earlier + posting.Total > original.Total)
            {
                return (null, $"The sale has {original.Total - earlier:0.00} left to return; this return is {posting.Total:0.00}.");
            }

            // A return gives back the tax that was charged, whatever the rate has become since.
            taxDate = original.TransactionDate;
            invoices = (await unit.CustomerDocuments.ListAsync(query => query.Where(item => item.SaleKey == posting.OriginalKey
                && item.Kind == CustomerDocumentKind.Invoice && customerIds.Contains(item.CustomerId)), ct).ConfigureAwait(false))
                .ToDictionary(item => item.CustomerId);

            var invoiceIds = invoices.Values.Select(item => item.Id).ToArray();
            var credited = (await unit.CustomerDocuments.ListAsync(query => query
                .Where(item => item.OriginalDocumentId != null && invoiceIds.Contains(item.OriginalDocumentId.Value)), ct).ConfigureAwait(false))
                .ToLookup(item => item.OriginalDocumentId!.Value, item => item.Total);

            var settled = await SettledOnInvoicesAsync(book.Id, invoiceIds, null, ct).ConfigureAwait(false);

            foreach (var charge in sale.Charges)
            {
                if (!invoices.TryGetValue(charge.CustomerId, out var invoice))
                {
                    return (null, $"The sale has no invoice for customer {customers[charge.CustomerId].Code} to credit.");
                }

                var left = invoice.Total - credited[invoice.Id].Sum();

                if (charge.Amount > left)
                {
                    return (null, $"Invoice {invoice.Reference} has {left:0.00} left to credit; this return credits {charge.Amount:0.00}.");
                }

                open[charge.CustomerId] = invoice.Total - settled.GetValueOrDefault(invoice.Id);
            }
        }

        var codeIds = sale.Lines.Select(line => line.TaxCodeId).Distinct().ToArray();
        var codes = (await unit.TaxCodes.ListAsync(query => query.Where(code => code.BookId == book.Id && codeIds.Contains(code.Id)), ct)
            .ConfigureAwait(false)).ToDictionary(code => code.Id);

        if (codes.Count != codeIds.Length)
        {
            return (null, "A line of this sale uses a tax code that is not in this set of books.");
        }

        (decimal Debit, decimal Credit) Debit(decimal amount) => isReturn ? (0m, amount) : (amount, 0m);
        (decimal Debit, decimal Credit) Credit(decimal amount) => isReturn ? (amount, 0m) : (0m, amount);

        var lines = new List<PostingLine>();

        foreach (var tender in sale.Tenders)
        {
            var (debit, credit) = Debit(tender.Amount);
            lines.Add(new PostingLine(TenderRole(tender.Method), sale.BranchId, debit, credit));
        }

        foreach (var line in sale.Lines.Where(line => line.NetAmount > 0))
        {
            var (debit, credit) = Credit(line.NetAmount);
            lines.Add(new PostingLine(SalesRole(line.IsMedicine, codes[line.TaxCodeId].Treatment), sale.BranchId, debit, credit, line.Description,
                new PostingTax(TaxDirection.Output, line.TaxCodeId, line.TaxRatePercent, line.NetAmount, line.TaxAmount, line.ProductId,
                    line.TaxInclusive)));
        }

        if (sale.Lines.Sum(line => line.TaxAmount) is var vat and > 0)
        {
            var (debit, credit) = Credit(vat);
            lines.Add(new PostingLine(PostingRoles.VatOutput, sale.BranchId, debit, credit));
        }

        if (lines.Count == 0)
        {
            return (null, null);
        }

        var shares = sale.Charges.Select(charge =>
        {
            var (debit, credit) = Debit(charge.Amount);
            return new LedgerLine(customers[charge.CustomerId].ReceivablesAccountId, sale.BranchId, debit, credit,
                $"{customers[charge.CustomerId].Code} {customers[charge.CustomerId].Name}");
        }).ToArray();

        var request = new PostingRequest(posting.LegalOwnerId, posting.Kind, posting.SourceKey, sale.TransactionDate,
            isReturn ? $"Sale return {sale.Reference}" : $"Sale {sale.Reference}", lines);

        var posted = await PostAutomaticAsync(book, request, ct, shares, taxDate).ConfigureAwait(false);

        if (!posted.IsSuccess)
        {
            return (null, posted.Message ?? "The ledger refused the posting.");
        }

        // Saved inside this transaction so the journal's posting date can be read back for the customer documents.
        await unit.CompleteAsync(ct).ConfigureAwait(false);
        var journal = (await unit.Journals.FindByIdAsync(posted.Data, ct).ConfigureAwait(false))!;

        foreach (var charge in sale.Charges)
        {
            var customer = customers[charge.CustomerId];
            var document = new CustomerDocument(book.Id, customer.Id, isReturn ? CustomerDocumentKind.CreditNote : CustomerDocumentKind.Invoice,
                posting.SourceKey, sale.Reference, sale.TransactionDate,
                isReturn ? sale.TransactionDate : charge.DueDate ?? sale.TransactionDate.AddDays(customer.PaymentTermsDays), journal.PostingDate!.Value,
                charge.Amount, isReturn ? invoices[customer.Id].Id : null, journal.Id, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.CustomerDocuments.CreateAsync(document, ct).ConfigureAwait(false);

            // A credit note settles its own invoice first; anything beyond what is still open stays with the customer as credit.
            if (isReturn && Math.Min(charge.Amount, open[customer.Id]) is var settle and > 0)
            {
                await unit.CustomerAllocations.CreateAsync(new CustomerAllocation(book.Id, customer.Id, invoices[customer.Id].Id,
                    CustomerAllocationSource.CreditNote, document.Id, settle, sale.TransactionDate, Actor)
                {
                    TenantId = tenant.TenantId
                }, ct).ConfigureAwait(false);
            }
        }

        return (journal.Id, null);
    }

    /// <summary>Dr the cash account with what arrived and Dr provider charges with the fees, Cr the provider's clearing account by branch.</summary>
    private async Task<(Guid? JournalId, string? Error)> PostSettlementAsync(AccountingBook book, SettlementPosting settlement, CancellationToken ct)
    {
        var account = await unit.CashAccounts.FirstOrDefaultAsync(item => item.Id == settlement.CashAccountId && item.BookId == book.Id, ct)
            .ConfigureAwait(false);

        if (account is null or { IsActive: false })
        {
            return (null, "The settlement was paid into an account that is not an active registered cash account of this set of books.");
        }

        var clearing = settlement.Provider == SettlementProvider.Card ? PostingRoles.CardClearing : PostingRoles.MpesaTillClearing;
        var lines = settlement.Lines.Where(line => line.FeeAmount > 0)
            .Select(line => new PostingLine(PostingRoles.BankCharges, line.BranchId, line.FeeAmount, 0m))
            .Concat(settlement.Lines.Select(line => new PostingLine(clearing, line.BranchId, 0m, line.GrossAmount))).ToArray();

        LedgerLine[] received = settlement.NetAmount > 0 ? [new LedgerLine(account.AccountId, account.BranchId, settlement.NetAmount, 0m)] : [];
        var label = settlement.Provider == SettlementProvider.Card ? "Card" : "M-Pesa";
        var posted = await PostAutomaticAsync(book, new PostingRequest(settlement.LegalOwnerId, JournalSources.ProviderSettlement, settlement.SettlementKey,
            settlement.TransactionDate, $"{label} settlement {settlement.Reference}", lines), ct, received).ConfigureAwait(false);

        return posted.IsSuccess ? (posted.Data, null) : (null, posted.Message ?? "The ledger refused the posting.");
    }

    /// <summary>
    /// The stock a sale took, or a return put back on the shelf, as one item of the stock posting queue. It waits its turn there, so
    /// the average it uses is the one in force at that point.
    /// </summary>
    private StockPostingItem? CostItem(SalePosting sale, SourcePosting posting)
    {
        var moved = sale.Lines.Where(line => line.StockQuantity > 0).ToArray();

        if (moved.Length == 0)
        {
            return null;
        }

        var isReturn = posting.OriginalKey is not null;
        var item = new StockPostingItem(sale.LegalOwnerId, isReturn ? JournalSources.SaleReturnCost : JournalSources.SaleCost, posting.SourceKey,
            posting.Reference, null, null, null, null, sale.TransactionDate, posting.RecordedAt, Actor)
        {
            TenantId = tenant.TenantId
        };

        foreach (var line in moved)
        {
            item.AddLine(sale.BranchId, line.ProductId!.Value, line.Description.Trim(), line.BaseUnit!.Trim(),
                isReturn ? line.StockQuantity : -line.StockQuantity, null, null);
        }

        return item;
    }

    private static string TenderRole(SaleTenderMethod method)
    {
        return method switch
        {
            SaleTenderMethod.Cash => PostingRoles.CashOnHand,
            SaleTenderMethod.MpesaTill => PostingRoles.MpesaTillClearing,
            SaleTenderMethod.Card => PostingRoles.CardClearing,
            _ => throw new InvalidOperationException("Unknown tender method.")
        };
    }

    private static string SalesRole(bool isMedicine, TaxTreatment treatment)
    {
        return !isMedicine ? PostingRoles.SalesNonMedicine : treatment switch
        {
            TaxTreatment.Standard => PostingRoles.SalesStandardRated,
            TaxTreatment.ZeroRated => PostingRoles.SalesZeroRated,
            TaxTreatment.Exempt => PostingRoles.SalesExempt,
            _ => PostingRoles.SalesNonMedicine
        };
    }
}
