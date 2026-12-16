using LP.Application.Features.Accounting.Receivables;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<IReadOnlyList<CustomerReceiptResponse>>> Handle(GetCustomerReceiptsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<CustomerReceiptResponse>>("Set of books not found.");
        }

        var status = request.Status is null ? (ReceivablesStatus?)null : Enum.Parse<ReceivablesStatus>(request.Status);
        var rows = await unit.CustomerReceipts.ListAsync(query => query
            .Where(item => item.BookId == request.BookId && (request.CustomerId == null || item.CustomerId == request.CustomerId)
                && (status == null || item.Status == status))
            .OrderByDescending(item => item.ReceiptDate).ThenByDescending(item => item.CreatedAt).Take(ReceivablesListLimit), ct).ConfigureAwait(false);

        var ids = rows.Select(item => item.Id).ToArray();
        var allocations = await unit.CustomerAllocations.ListAsync(query => query.Where(item => item.Source == CustomerAllocationSource.Receipt
            && ids.Contains(item.SourceId)).OrderBy(item => item.CreatedAt), ct).ConfigureAwait(false);

        var refunds = await unit.CustomerReceipts.ListAsync(query => query.Where(item => item.Status == ReceivablesStatus.Posted
            && item.RefundOfId != null && ids.Contains(item.RefundOfId.Value)), ct).ConfigureAwait(false);

        var invoiceIds = allocations.Select(item => item.InvoiceId).Distinct().ToArray();
        var invoices = (await unit.CustomerDocuments.ListAsync(query => query.Where(item => invoiceIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => item.Reference);

        var refundedIds = rows.Where(item => item.RefundOfId.HasValue).Select(item => item.RefundOfId!.Value).Distinct().ToArray();
        var refunded = (await unit.CustomerReceipts.ListAsync(query => query.Where(item => refundedIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => item.Reference);

        var customers = await CustomerNamesAsync(rows.Select(item => item.CustomerId), ct).ConfigureAwait(false);
        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.MoneyAccountId), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<CustomerReceiptResponse>>(rows.Select(item =>
        {
            var own = allocations.Where(allocation => allocation.SourceId == item.Id).ToArray();
            var live = item.Status != ReceivablesStatus.Discarded;
            var allocated = live ? own.Sum(allocation => allocation.Amount) : 0m;
            var given = refunds.Where(refund => refund.RefundOfId == item.Id).Sum(refund => refund.Amount);
            return new CustomerReceiptResponse(item.Id, item.BookId, item.CustomerId, customers.GetValueOrDefault(item.CustomerId, ""),
                item.Kind.ToString(), item.MoneyAccountId, Label(accounts, item.MoneyAccountId), item.BranchId, item.ReceiptDate, item.Reference,
                item.Amount, allocated, given, live && item.Kind != CustomerReceiptKind.Refund ? item.Amount - allocated - given : 0m,
                item.RefundOfId, item.RefundOfId is { } source ? refunded.GetValueOrDefault(source) : null, item.Status.ToString(), item.CreatedBy,
                names[item.CreatedBy], item.CreatedAt, item.PostedBy, Name(names, item.PostedBy), item.PostedAt, item.JournalId,
                own.Select(allocation => new CustomerAllocationResponse(allocation.Id, allocation.InvoiceId,
                    invoices.GetValueOrDefault(allocation.InvoiceId, ""), allocation.Amount, allocation.EffectiveDate,
                    item.Status == ReceivablesStatus.Posted, allocation.JournalId)).ToArray());
        }).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateCustomerReceiptCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);
            var customer = await unit.Customers.FirstOrDefaultAsync(item => item.Id == input.CustomerId && item.BookId == input.BookId, ct)
                .ConfigureAwait(false);

            if (book is null || customer is null)
            {
                return Fail("Choose a customer of this set of books.");
            }

            var kind = Enum.Parse<CustomerReceiptKind>(input.Kind);

            if (await PaymentAccountErrorAsync(book, input.MoneyAccountId, input.BranchId, ct, kind != CustomerReceiptKind.Refund)
                .ConfigureAwait(false) is { } accountError)
            {
                return Fail(accountError);
            }

            var creditAccountId = customer.ReceivablesAccountId;

            if (kind == CustomerReceiptKind.Deposit)
            {
                if (await RoleAccountAsync(book.Id, PostingRoles.CustomerDeposits, ct).ConfigureAwait(false) is not { } deposits)
                {
                    return Fail($"No account is mapped to posting role {PostingRoles.CustomerDeposits}.");
                }

                if (!await IsControlAccountAsync(book.Id, deposits, AccountType.Liability, ct).ConfigureAwait(false))
                {
                    return Fail("Customer deposits need an active liability control account, such as 2300 Customer deposits.");
                }

                creditAccountId = deposits;
            }
            else if (kind == CustomerReceiptKind.Refund)
            {
                var source = await unit.CustomerReceipts.FirstOrDefaultAsync(item => item.Id == input.RefundOfId, ct).ConfigureAwait(false);

                if (await RefundErrorAsync(source, customer.Id, input.ReceiptDate, input.Amount, ct).ConfigureAwait(false) is { } refundError)
                {
                    return Fail(refundError);
                }

                creditAccountId = source!.CreditAccountId;
            }

            var period = await ChoosePeriodAsync(book.Id, input.ReceiptDate, false, false, ct).ConfigureAwait(false);

            if (period.Error is not null)
            {
                return Fail(period.Error);
            }

            var planned = input.Allocations.ToDictionary(line => line.InvoiceId, line => line.Amount);

            if (await CustomerAllocationErrorAsync(book.Id, customer.Id, planned, ct).ConfigureAwait(false) is { } allocationError)
            {
                return Fail(allocationError);
            }

            var receipt = new CustomerReceipt(book.Id, customer.Id, kind, input.MoneyAccountId, input.BranchId, creditAccountId, input.ReceiptDate,
                input.Reference, input.Amount, input.RefundOfId, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.CustomerReceipts.CreateAsync(receipt, ct).ConfigureAwait(false);
            var invoiceIds = planned.Keys.ToArray();
            var invoiceDates = (await unit.CustomerDocuments.ListAsync(query => query.Where(item => invoiceIds.Contains(item.Id)), ct).ConfigureAwait(false))
                .ToDictionary(item => item.Id, item => item.DocumentDate);

            foreach (var (invoiceId, amount) in planned)
            {
                var effective = invoiceDates[invoiceId] > receipt.ReceiptDate ? invoiceDates[invoiceId] : receipt.ReceiptDate;
                await unit.CustomerAllocations.CreateAsync(new CustomerAllocation(book.Id, customer.Id, invoiceId, CustomerAllocationSource.Receipt,
                    receipt.Id, amount, effective, Actor)
                {
                    TenantId = tenant.TenantId
                }, ct).ConfigureAwait(false);
            }

            return await SaveAsync(receipt.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(PostCustomerReceiptCommand request, CancellationToken ct)
    {
        var located = await unit.CustomerReceipts.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Customer receipt not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var receipt = await unit.CustomerReceipts.FindByIdAsync(request.Id, ct).ConfigureAwait(false);
            var refund = located.Kind == CustomerReceiptKind.Refund;
            var name = refund ? "customer refund" : located.Kind == CustomerReceiptKind.Deposit ? "customer deposit" : "customer receipt";

            if (receipt is null || receipt.Status != ReceivablesStatus.Draft)
            {
                return Fail($"Only a draft {name} can be posted.");
            }

            if (!receipt.CanPost(Actor))
            {
                return Fail($"A {name} must be posted by someone other than the person who prepared it.");
            }

            var book = await BookAsync(receipt.BookId, ct).ConfigureAwait(false);
            var customer = await unit.Customers.FindByIdAsync(receipt.CustomerId, ct).ConfigureAwait(false);

            if (await PaymentAccountErrorAsync(book!, receipt.MoneyAccountId, receipt.BranchId, ct, !refund).ConfigureAwait(false) is { } accountError)
            {
                return Fail(accountError);
            }

            // Invoices may have been settled, and receipts used, by something else since the draft was prepared.
            if (refund)
            {
                var source = await unit.CustomerReceipts.FirstOrDefaultAsync(item => item.Id == receipt.RefundOfId, ct).ConfigureAwait(false);

                if (await RefundErrorAsync(source, receipt.CustomerId, receipt.ReceiptDate, receipt.Amount, ct).ConfigureAwait(false) is { } refundError)
                {
                    return Fail(refundError);
                }
            }

            var planned = (await unit.CustomerAllocations.ListAsync(query => query.Where(item => item.Source == CustomerAllocationSource.Receipt
                && item.SourceId == receipt.Id), ct).ConfigureAwait(false)).ToDictionary(item => item.InvoiceId, item => item.Amount);

            if (await CustomerAllocationErrorAsync(receipt.BookId, receipt.CustomerId, planned, ct).ConfigureAwait(false) is { } allocationError)
            {
                return Fail(allocationError + " Discard this receipt and prepare it again.");
            }

            var money = (Account: receipt.MoneyAccountId, Branch: receipt.BranchId);
            var credit = (Account: receipt.CreditAccountId, Branch: (Guid?)null);
            var (debited, credited) = refund ? (credit, money) : (money, credit);
            LedgerLine[] lines =
            [
                new(debited.Account, debited.Branch, receipt.Amount, 0m),
                new(credited.Account, credited.Branch, 0m, receipt.Amount)
            ];

            var (sourceKind, narration) = receipt.Kind switch
            {
                CustomerReceiptKind.Deposit => (JournalSources.CustomerDeposit, $"Deposit {receipt.Reference} from {customer!.Code} {customer.Name}"),
                CustomerReceiptKind.Refund => (JournalSources.CustomerRefund, $"Refund {receipt.Reference} to {customer!.Code} {customer.Name}"),
                _ => (JournalSources.CustomerReceipt, $"Receipt {receipt.Reference} from {customer!.Code} {customer.Name}")
            };

            var posted = await PostLinesAsync(book!, sourceKind, receipt.Id.ToString("D"), receipt.ReceiptDate, Clip(narration, 500), lines, false, ct)
                .ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            receipt.MarkPosted(posted.Data, Actor, Now);
            return AppResponses.Success(receipt.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardCustomerReceiptCommand request, CancellationToken ct)
    {
        var row = await unit.CustomerReceipts.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Customer receipt not found.");
        }

        // Its planned allocations stay on record and never count: only a posted receipt settles invoices.
        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft customer receipt can be discarded.");
    }

    public async Task<AppResponse<Guid>> Handle(AllocateCustomerCreditCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var receipt = await unit.CustomerReceipts.FirstOrDefaultAsync(item => item.Id == input.SourceId && item.Kind != CustomerReceiptKind.Refund
            && item.Status == ReceivablesStatus.Posted, ct).ConfigureAwait(false);

        var note = receipt is null
            ? await unit.CustomerDocuments.FirstOrDefaultAsync(item => item.Id == input.SourceId && item.Kind == CustomerDocumentKind.CreditNote, ct)
                .ConfigureAwait(false)
            : null;

        if (receipt is null && note is null)
        {
            return Fail("Allocate from a posted receipt, deposit or credit note.");
        }

        var bookId = receipt?.BookId ?? note!.BookId;
        var customerId = receipt?.CustomerId ?? note!.CustomerId;
        var sourceDate = receipt?.ReceiptDate ?? note!.DocumentDate;
        var sourceTotal = receipt?.Amount ?? note!.Total;

        return await WriteAsync(bookId, async () =>
        {
            var invoice = await unit.CustomerDocuments.FirstOrDefaultAsync(item => item.Id == input.InvoiceId && item.CustomerId == customerId
                && item.Kind == CustomerDocumentKind.Invoice, ct).ConfigureAwait(false);

            if (invoice is null)
            {
                return Fail("Allocate to an invoice of the same customer.");
            }

            if (input.Date < sourceDate || input.Date < invoice.DocumentDate)
            {
                return Fail("An allocation cannot be dated before the invoice or the money or credit note it uses.");
            }

            var unused = sourceTotal - (await UsedFromSourcesAsync(bookId, [input.SourceId], null, ct).ConfigureAwait(false)).GetValueOrDefault(input.SourceId);

            if (input.Amount > unused)
            {
                return Fail($"Only {unused:0.00} of this {(receipt is null ? "credit note" : receipt.Kind == CustomerReceiptKind.Deposit ? "deposit" : "receipt")} is unused.");
            }

            if (await CustomerAllocationErrorAsync(bookId, customerId, new Dictionary<Guid, decimal> { [invoice.Id] = input.Amount }, ct)
                .ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            var allocation = new CustomerAllocation(bookId, customerId, invoice.Id,
                receipt is null ? CustomerAllocationSource.CreditNote : CustomerAllocationSource.Receipt, input.SourceId, input.Amount, input.Date, Actor)
            {
                TenantId = tenant.TenantId
            };

            // A receipt already sits on the receivables account. A deposit is a liability until it is used, so using it is a posting.
            if (receipt is { Kind: CustomerReceiptKind.Deposit })
            {
                var book = await BookAsync(bookId, ct).ConfigureAwait(false);
                var customer = await unit.Customers.FindByIdAsync(customerId, ct).ConfigureAwait(false);
                var posted = await PostLinesAsync(book!, JournalSources.CustomerDepositUsed, allocation.Id.ToString("D"), input.Date,
                    Clip($"Deposit {receipt.Reference} of {customer!.Code} {customer.Name} used for invoice {invoice.Reference}", 500),
                    [new LedgerLine(receipt.CreditAccountId, null, input.Amount, 0m), new LedgerLine(customer.ReceivablesAccountId, null, 0m, input.Amount)],
                    false, ct).ConfigureAwait(false);

                if (!posted.IsSuccess)
                {
                    return posted;
                }

                allocation.MarkDepositUsed(posted.Data);
            }

            await unit.CustomerAllocations.CreateAsync(allocation, ct).ConfigureAwait(false);
            return await SaveAsync(allocation.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    /// <summary>A refund gives back money of a posted receipt or deposit of the same customer that is still unused.</summary>
    private async Task<string?> RefundErrorAsync(CustomerReceipt? source, Guid customerId, DateOnly date, decimal amount, CancellationToken ct)
    {
        if (source is null || source.CustomerId != customerId || source.Kind == CustomerReceiptKind.Refund || source.Status != ReceivablesStatus.Posted)
        {
            return "Refund a posted receipt or deposit of this customer.";
        }

        if (date < source.ReceiptDate)
        {
            return $"A refund cannot be dated before the money was received ({source.ReceiptDate:yyyy-MM-dd}).";
        }

        var unused = source.Amount - (await UsedFromSourcesAsync(source.BookId, [source.Id], null, ct).ConfigureAwait(false)).GetValueOrDefault(source.Id);
        return amount > unused ? $"Only {unused:0.00} of {source.Reference} is unused; {amount:0.00} cannot be refunded." : null;
    }

    /// <summary>Each planned amount goes to an invoice of the customer and is no more than what is still open on it.</summary>
    private async Task<string?> CustomerAllocationErrorAsync(Guid bookId, Guid customerId, IReadOnlyDictionary<Guid, decimal> planned, CancellationToken ct)
    {
        if (planned.Count == 0)
        {
            return null;
        }

        var ids = planned.Keys.ToArray();
        var invoices = await unit.CustomerDocuments.ListAsync(query => query.Where(item => ids.Contains(item.Id) && item.BookId == bookId
            && item.CustomerId == customerId && item.Kind == CustomerDocumentKind.Invoice), ct).ConfigureAwait(false);

        if (invoices.Count != ids.Length)
        {
            return "Allocate only to invoices of this customer.";
        }

        var settled = await SettledOnInvoicesAsync(bookId, ids, null, ct).ConfigureAwait(false);
        var over = invoices.FirstOrDefault(item => planned[item.Id] > item.Total - settled.GetValueOrDefault(item.Id));
        return over is null
            ? null
            : $"Invoice {over.Reference} has {over.Total - settled.GetValueOrDefault(over.Id):0.00} open; {planned[over.Id]:0.00} cannot be allocated to it.";
    }
}
