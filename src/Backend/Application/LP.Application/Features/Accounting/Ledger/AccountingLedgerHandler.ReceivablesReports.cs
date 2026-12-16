using LP.Application.Features.Accounting.Receivables;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Payables;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    /// <summary>
    /// Open invoices by days past due on a date, per customer, with unused credit (receipts and credit notes not yet set against an
    /// invoice) and deposits held beside them. Everything counts from its own date.
    /// </summary>
    public async Task<AppResponse<AgedReceivablesResponse>> Handle(GetAgedReceivablesQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<AgedReceivablesResponse>("Set of books not found.");
        }

        var asAt = request.AsAt;
        var customers = await unit.Customers.ListAsync(query => query.Where(item => item.BookId == request.BookId).OrderBy(item => item.Code), ct)
            .ConfigureAwait(false);

        var balances = await CustomerBalancesAsync(request.BookId, asAt, false, ct).ConfigureAwait(false);
        var settled = SettledInvoices(request.BookId, asAt);
        // Only invoices with something open are read, so settled history does not slow the report down.
        var open = await unit.CustomerDocuments.ListAsync(query => query
            .Where(item => item.BookId == request.BookId && item.Kind == CustomerDocumentKind.Invoice && item.DocumentDate <= asAt)
            .Select(item => new
            {
                item.CustomerId,
                item.DueDate,
                Open = item.Total - settled.Where(row => row.InvoiceId == item.Id).Sum(row => row.Amount)
            })
            .Where(item => item.Open != 0), ct).ConfigureAwait(false);

        var byCustomer = open.ToLookup(item => item.CustomerId);
        var rows = new List<AgedReceivablesRow>();

        foreach (var customer in customers)
        {
            var buckets = new decimal[5];

            foreach (var invoice in byCustomer[customer.Id])
            {
                buckets[PayablesRules.AgeingBucket(invoice.DueDate, asAt)] += invoice.Open;
            }

            var balance = balances.GetValueOrDefault(customer.Id);
            // What is open less what is owed is exactly the credit the customer has not used.
            var unused = buckets.Sum() - balance.Owed;

            if (buckets.Any(amount => amount != 0) || unused != 0 || balance.Deposits != 0)
            {
                rows.Add(new AgedReceivablesRow(customer.Id, customer.Code, customer.Name, buckets[0], buckets[1], buckets[2], buckets[3], buckets[4],
                    unused, balance.Owed, balance.Deposits));
            }
        }

        var totals = new AgedReceivablesRow(Guid.Empty, "", "Total", rows.Sum(row => row.Current), rows.Sum(row => row.Days1To30),
            rows.Sum(row => row.Days31To60), rows.Sum(row => row.Days61To90), rows.Sum(row => row.Over90), rows.Sum(row => row.UnusedCredit),
            rows.Sum(row => row.Balance), rows.Sum(row => row.Deposits));

        return AppResponses.Success(new AgedReceivablesResponse(request.BookId, asAt, rows, totals));
    }

    /// <summary>
    /// Everything that changed what one customer owes between two dates, with the balance before and after. A deposit appears only
    /// when it is used; what is still held is shown at the end.
    /// </summary>
    public async Task<AppResponse<CustomerStatementResponse>> Handle(GetCustomerStatementQuery request, CancellationToken ct)
    {
        var customer = await unit.Customers.FirstOrDefaultAsync(item => item.Id == request.CustomerId, ct).ConfigureAwait(false);

        if (customer is null)
        {
            return AppResponses.Failure<CustomerStatementResponse>("Customer not found.");
        }

        var (from, to) = (request.From, request.To);
        var opening = (await CustomerBalancesAsync(customer.BookId, from.AddDays(-1), false, ct).ConfigureAwait(false)).GetValueOrDefault(customer.Id).Owed;
        var held = (await CustomerBalancesAsync(customer.BookId, to, false, ct).ConfigureAwait(false)).GetValueOrDefault(customer.Id).Deposits;
        var documents = await unit.CustomerDocuments.ListAsync(query => query.Where(item => item.CustomerId == customer.Id
            && item.DocumentDate >= from && item.DocumentDate <= to), ct).ConfigureAwait(false);

        var receipts = await unit.CustomerReceipts.ListAsync(query => query.Where(item => item.CustomerId == customer.Id
            && item.Status == ReceivablesStatus.Posted && item.CreditAccountId == customer.ReceivablesAccountId
            && item.ReceiptDate >= from && item.ReceiptDate <= to), ct).ConfigureAwait(false);

        var deposits = unit.CustomerReceipts.FindAll();
        var used = await unit.CustomerAllocations.ListAsync(query => query
            .Where(item => item.CustomerId == customer.Id && item.JournalId != null && item.EffectiveDate >= from && item.EffectiveDate <= to)
            .Join(deposits, item => item.SourceId, deposit => deposit.Id,
                (item, deposit) => new { item.EffectiveDate, item.CreatedAt, item.Amount, deposit.Reference }), ct).ConfigureAwait(false);

        var entries = documents.Select(item => (Date: item.DocumentDate, At: item.CreatedAt, Kind: item.Kind.ToString(), item.Reference,
                Amount: item.Kind == CustomerDocumentKind.Invoice ? item.Total : -item.Total))
            .Concat(receipts.Select(item => (Date: item.ReceiptDate, At: item.PostedAt!.Value, Kind: item.Kind.ToString(), item.Reference,
                Amount: item.Kind == CustomerReceiptKind.Refund ? item.Amount : -item.Amount)))
            .Concat(used.Select(item => (Date: item.EffectiveDate, At: item.CreatedAt, Kind: "DepositUsed", item.Reference, Amount: -item.Amount)))
            .OrderBy(item => item.Date).ThenBy(item => item.At);

        var balance = opening;
        var lines = new List<CustomerStatementLine>();

        foreach (var entry in entries)
        {
            balance += entry.Amount;
            lines.Add(new CustomerStatementLine(entry.Date, entry.Kind, entry.Reference, Math.Max(entry.Amount, 0m), Math.Max(-entry.Amount, 0m), balance));
        }

        return AppResponses.Success(new CustomerStatementResponse(customer.Id, customer.Code, customer.Name, from, to, opening, lines, balance, held));
    }

    /// <summary>
    /// What customers owe against each receivables control account, and what is held for them against each deposits account. Only
    /// this subledger posts to these accounts, so a difference points at a fault to investigate. Late sales count from their posting
    /// date here, as the ledger counts them.
    /// </summary>
    public async Task<AppResponse<ReceivablesReconciliationResponse>> Handle(GetReceivablesReconciliationQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<ReceivablesReconciliationResponse>("Set of books not found.");
        }

        var (bookId, asAt) = (request.BookId, request.AsAt);
        var customers = await unit.Customers.ListAsync(query => query.Where(item => item.BookId == bookId), ct).ConfigureAwait(false);
        var balances = await CustomerBalancesAsync(bookId, asAt, true, ct).ConfigureAwait(false);
        var owed = customers.GroupBy(item => item.ReceivablesAccountId)
            .ToDictionary(group => group.Key, group => group.Sum(item => balances.GetValueOrDefault(item.Id).Owed));

        var receivables = customers.Select(item => item.ReceivablesAccountId).ToHashSet();
        var ownAccounts = receivables.ToArray();

        // Deposits are grouped by the account each one credited, which a later change of the posting role does not move.
        var deposits = (await unit.CustomerReceipts.ListAsync(query => query
            .Where(item => item.BookId == bookId && item.Status == ReceivablesStatus.Posted && item.ReceiptDate <= asAt
                && !ownAccounts.Contains(item.CreditAccountId))
            .GroupBy(item => item.CreditAccountId)
            .Select(group => new { group.Key, Amount = group.Sum(item => item.Kind == CustomerReceiptKind.Refund ? -item.Amount : item.Amount) }), ct)
            .ConfigureAwait(false)).ToDictionary(item => item.Key, item => item.Amount);

        var sources = unit.CustomerReceipts.FindAll();
        var used = await unit.CustomerAllocations.ListAsync(query => query
            .Where(item => item.BookId == bookId && item.JournalId != null && item.EffectiveDate <= asAt)
            .Join(sources, item => item.SourceId, deposit => deposit.Id, (item, deposit) => new { deposit.CreditAccountId, item.Amount })
            .GroupBy(item => item.CreditAccountId)
            .Select(group => new { group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);

        foreach (var row in used)
        {
            deposits[row.Key] = deposits.GetValueOrDefault(row.Key) - row.Amount;
        }

        foreach (var role in new[] { PostingRoles.TradeReceivables, PostingRoles.SchemeReceivables })
        {
            if (await RoleAccountAsync(bookId, role, ct).ConfigureAwait(false) is { } id)
            {
                receivables.Add(id);
            }
        }

        if (await RoleAccountAsync(bookId, PostingRoles.CustomerDeposits, ct).ConfigureAwait(false) is { } depositsAccount)
        {
            deposits.TryAdd(depositsAccount, 0m);
        }

        var ids = receivables.Concat(deposits.Keys).ToArray();
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == bookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= asAt);

        var ledger = (await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .Where(line => ids.Contains(line.AccountId))
            .GroupBy(line => line.AccountId)
            .Select(group => new { group.Key, Balance = group.Sum(line => line.Debit - line.Credit) }), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Key, item => item.Balance);

        var accounts = await AccountsAsync(bookId, ids, ct).ConfigureAwait(false);

        ReceivablesReconciliationRow Row(Guid id, string kind, decimal subledger, decimal balance)
        {
            return new ReceivablesReconciliationRow(id, Label(accounts, id), kind, subledger, balance, subledger - balance);
        }

        var rows = receivables.Select(id => Row(id, "Receivables", owed.GetValueOrDefault(id), ledger.GetValueOrDefault(id)))
            .Concat(deposits.Select(item => Row(item.Key, "Deposits", item.Value, -ledger.GetValueOrDefault(item.Key))))
            .OrderBy(row => row.Account, StringComparer.Ordinal).ToArray();

        return AppResponses.Success(new ReceivablesReconciliationResponse(bookId, asAt, rows));
    }
}
