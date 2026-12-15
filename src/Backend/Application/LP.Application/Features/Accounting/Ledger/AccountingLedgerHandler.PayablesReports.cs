using LP.Application.Features.Accounting.Payables;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Payables;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    /// <summary>
    /// Open invoices by days past due on a date, per supplier, with unused credit (advances and credit notes not yet set against
    /// an invoice) shown beside them. Documents and allocations count from their own dates.
    /// </summary>
    public async Task<AppResponse<AgedPayablesResponse>> Handle(GetAgedPayablesQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<AgedPayablesResponse>("Set of books not found.");
        }

        var asAt = request.AsAt;
        var suppliers = await unit.Suppliers.ListAsync(query => query.Where(item => item.BookId == request.BookId).OrderBy(item => item.Code), ct)
            .ConfigureAwait(false);
        var documents = await PostedDocumentsAsync(request.BookId, asAt, ct).ConfigureAwait(false);
        var payments = await unit.SupplierPayments.ListAsync(query => query.Where(item => item.BookId == request.BookId
            && item.Status == PayablesStatus.Posted && item.PaymentDate <= asAt), ct).ConfigureAwait(false);
        var toInvoices = await AppliedToInvoicesAsync(request.BookId,
            documents.Where(item => item.Kind == SupplierDocumentKind.Invoice).Select(item => item.Id).ToArray(), asAt, ct).ConfigureAwait(false);
        var fromSources = await AppliedFromSourcesAsync(request.BookId,
            documents.Where(item => item.Kind == SupplierDocumentKind.CreditNote).Select(item => item.Id).Concat(payments.Select(item => item.Id)).ToArray(),
            asAt, ct).ConfigureAwait(false);

        var rows = new List<AgedPayablesRow>();

        foreach (var supplier in suppliers)
        {
            var buckets = new decimal[5];

            foreach (var invoice in documents.Where(item => item.SupplierId == supplier.Id && item.Kind == SupplierDocumentKind.Invoice))
            {
                buckets[PayablesRules.AgeingBucket(invoice.DueDate, asAt)] += invoice.Total - toInvoices.GetValueOrDefault(invoice.Id);
            }

            var credit = documents.Where(item => item.SupplierId == supplier.Id && item.Kind == SupplierDocumentKind.CreditNote)
                    .Sum(item => item.Total - fromSources.GetValueOrDefault(item.Id))
                + payments.Where(item => item.SupplierId == supplier.Id).Sum(item => item.Amount - fromSources.GetValueOrDefault(item.Id));

            if (buckets.Any(amount => amount != 0) || credit != 0)
            {
                rows.Add(new AgedPayablesRow(supplier.Id, supplier.Code, supplier.Name, buckets[0], buckets[1], buckets[2], buckets[3], buckets[4],
                    credit, buckets.Sum() - credit));
            }
        }

        var totals = new AgedPayablesRow(Guid.Empty, "", "Total", rows.Sum(row => row.Current), rows.Sum(row => row.Days1To30),
            rows.Sum(row => row.Days31To60), rows.Sum(row => row.Days61To90), rows.Sum(row => row.Over90), rows.Sum(row => row.UnallocatedCredit),
            rows.Sum(row => row.Balance));
        return AppResponses.Success(new AgedPayablesResponse(request.BookId, asAt, rows, totals));
    }

    /// <summary>Every posted invoice, credit note and payment of one supplier between two dates, with the balance before and after.</summary>
    public async Task<AppResponse<SupplierStatementResponse>> Handle(GetSupplierStatementQuery request, CancellationToken ct)
    {
        var supplier = await unit.Suppliers.FirstOrDefaultAsync(item => item.Id == request.SupplierId, ct).ConfigureAwait(false);

        if (supplier is null)
        {
            return AppResponses.Failure<SupplierStatementResponse>("Supplier not found.");
        }

        var opening = (await SupplierBalancesAsync(supplier.BookId, request.From.AddDays(-1), ct).ConfigureAwait(false)).GetValueOrDefault(supplier.Id);
        var documents = await unit.SupplierDocuments.ListAsync(query => query.Where(item => item.SupplierId == supplier.Id
            && item.Status == PayablesStatus.Posted && item.DocumentDate >= request.From && item.DocumentDate <= request.To), ct).ConfigureAwait(false);
        var payments = await unit.SupplierPayments.ListAsync(query => query.Where(item => item.SupplierId == supplier.Id
            && item.Status == PayablesStatus.Posted && item.PaymentDate >= request.From && item.PaymentDate <= request.To), ct).ConfigureAwait(false);
        var entries = documents.Select(item => (Date: item.DocumentDate, item.PostedAt, Kind: item.Kind.ToString(), item.Id, Reference: item.SupplierReference,
                item.Narration, Charges: item.Kind == SupplierDocumentKind.Invoice ? item.Total : 0m,
                Credits: item.Kind == SupplierDocumentKind.CreditNote ? item.Total : 0m))
            .Concat(payments.Select(item => (Date: item.PaymentDate, item.PostedAt, Kind: "Payment", item.Id, item.Reference,
                Narration: "Payment", Charges: 0m, Credits: item.Amount)))
            .OrderBy(item => item.Date).ThenBy(item => item.PostedAt);
        var balance = opening;
        var lines = new List<SupplierStatementLine>();

        foreach (var entry in entries)
        {
            balance += entry.Charges - entry.Credits;
            lines.Add(new SupplierStatementLine(entry.Date, entry.Kind, entry.Id, entry.Reference, entry.Narration, entry.Charges, entry.Credits, balance));
        }

        return AppResponses.Success(new SupplierStatementResponse(supplier.Id, supplier.Code, supplier.Name, request.From, request.To, opening, lines,
            balance));
    }

    /// <summary>
    /// The suppliers' balances on each payables control account against that account's ledger balance on a date. Only the
    /// payables subledger posts to these accounts, so a difference points at a fault to investigate.
    /// </summary>
    public async Task<AppResponse<PayablesReconciliationResponse>> Handle(GetPayablesReconciliationQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<PayablesReconciliationResponse>("Set of books not found.");
        }

        var asAt = request.AsAt;
        var suppliers = await unit.Suppliers.ListAsync(query => query.Where(item => item.BookId == request.BookId), ct).ConfigureAwait(false);
        var balances = await SupplierBalancesAsync(request.BookId, asAt, ct).ConfigureAwait(false);
        var accountIds = suppliers.Select(item => item.PayablesAccountId).ToHashSet();

        if (await RoleAccountAsync(request.BookId, PostingRoles.TradePayables, ct).ConfigureAwait(false) is { } trade)
        {
            accountIds.Add(trade);
        }

        var ids = accountIds.ToArray();
        var journals = unit.Journals.FindAll().Where(journal => journal.BookId == request.BookId && journal.Status == JournalStatus.Posted
            && journal.PostingDate <= asAt);
        var ledger = await unit.JournalLines.ListAsync(query => query
            .Join(journals, line => line.JournalId, journal => journal.Id, (line, journal) => line)
            .Where(line => ids.Contains(line.AccountId))
            .GroupBy(line => line.AccountId)
            .Select(group => new { AccountId = group.Key, Balance = group.Sum(line => line.Credit - line.Debit) }), ct).ConfigureAwait(false);
        var accounts = await AccountsAsync(request.BookId, ids, ct).ConfigureAwait(false);
        var rows = ids.Select(id =>
            {
                var own = suppliers.Where(item => item.PayablesAccountId == id).ToArray();
                var subledger = own.Sum(item => balances.GetValueOrDefault(item.Id));
                var ledgerBalance = ledger.FirstOrDefault(item => item.AccountId == id)?.Balance ?? 0m;
                return new PayablesReconciliationRow(id, Label(accounts, id), own.Length, subledger, ledgerBalance, subledger - ledgerBalance);
            })
            .OrderBy(row => row.Account, StringComparer.Ordinal).ToArray();
        return AppResponses.Success(new PayablesReconciliationResponse(request.BookId, asAt, rows));
    }

    /// <summary>What each supplier is owed from posted documents, optionally on a date: invoices less credit notes and payments.</summary>
    private async Task<Dictionary<Guid, decimal>> SupplierBalancesAsync(Guid bookId, DateOnly? asAt, CancellationToken ct)
    {
        var documents = await unit.SupplierDocuments.ListAsync(query => query
            .Where(item => item.BookId == bookId && item.Status == PayablesStatus.Posted && (asAt == null || item.DocumentDate <= asAt))
            .GroupBy(item => new { item.SupplierId, item.Kind })
            .Select(group => new { group.Key.SupplierId, group.Key.Kind, Total = group.Sum(item => item.Total) }), ct).ConfigureAwait(false);
        var payments = await unit.SupplierPayments.ListAsync(query => query
            .Where(item => item.BookId == bookId && item.Status == PayablesStatus.Posted && (asAt == null || item.PaymentDate <= asAt))
            .GroupBy(item => item.SupplierId)
            .Select(group => new { SupplierId = group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);
        var balances = new Dictionary<Guid, decimal>();

        foreach (var row in documents)
        {
            balances[row.SupplierId] = balances.GetValueOrDefault(row.SupplierId) + (row.Kind == SupplierDocumentKind.Invoice ? row.Total : -row.Total);
        }

        foreach (var row in payments)
        {
            balances[row.SupplierId] = balances.GetValueOrDefault(row.SupplierId) - row.Amount;
        }

        return balances;
    }

    private Task<List<SupplierDocument>> PostedDocumentsAsync(Guid bookId, DateOnly asAt, CancellationToken ct)
    {
        return unit.SupplierDocuments.ListAsync(query => query.Where(item => item.BookId == bookId && item.Status == PayablesStatus.Posted
            && item.DocumentDate <= asAt), ct);
    }
}
