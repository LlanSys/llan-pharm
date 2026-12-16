using LP.Application.Features.Accounting.Receivables;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Receivables.Entities;
using LP.Domain.Features.Accounting.Receivables.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// Receivables (M13.6): customer and scheme accounts, the invoices and credit notes sales issue, receipts, deposits and refunds and
/// their allocation, and the queue that takes sales and provider settlements into the ledger.
/// </summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<GetCustomersQuery, AppResponse<IReadOnlyList<CustomerResponse>>>,
    IRequestHandler<CreateCustomerCommand, AppResponse<Guid>>,
    IRequestHandler<UpdateCustomerCommand, AppResponse<Guid>>,
    IRequestHandler<GetCustomerCreditQuery, AppResponse<CustomerCreditResponse>>,
    IRequestHandler<GetCustomerDocumentsQuery, AppResponse<IReadOnlyList<CustomerDocumentResponse>>>,
    IRequestHandler<GetCustomerReceiptsQuery, AppResponse<IReadOnlyList<CustomerReceiptResponse>>>,
    IRequestHandler<CreateCustomerReceiptCommand, AppResponse<Guid>>,
    IRequestHandler<PostCustomerReceiptCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardCustomerReceiptCommand, AppResponse<Guid>>,
    IRequestHandler<AllocateCustomerCreditCommand, AppResponse<Guid>>,
    IRequestHandler<GetAgedReceivablesQuery, AppResponse<AgedReceivablesResponse>>,
    IRequestHandler<GetCustomerStatementQuery, AppResponse<CustomerStatementResponse>>,
    IRequestHandler<GetReceivablesReconciliationQuery, AppResponse<ReceivablesReconciliationResponse>>,
    IRequestHandler<GetSourcePostingsQuery, AppResponse<LedgerPage<SourcePostingResponse>>>,
    IRequestHandler<ProcessSourcePostingsCommand, AppResponse<SourcePostingRunResponse>>
{
    private const int ReceivablesListLimit = 200;

    public async Task<AppResponse<IReadOnlyList<CustomerResponse>>> Handle(GetCustomersQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<CustomerResponse>>("Set of books not found.");
        }

        var customers = await unit.Customers.ListAsync(query => query.Where(item => item.BookId == request.BookId).OrderBy(item => item.Code), ct)
            .ConfigureAwait(false);

        var balances = await CustomerBalancesAsync(request.BookId, null, false, ct).ConfigureAwait(false);
        var accounts = await AccountsAsync(request.BookId, customers.Select(item => item.ReceivablesAccountId), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<CustomerResponse>>(customers.Select(item =>
        {
            var balance = balances.GetValueOrDefault(item.Id);
            return new CustomerResponse(item.Id, item.BookId, item.Code, item.Kind.ToString(), item.Name, item.KraPin, item.PaymentTermsDays,
                item.CreditLimit, item.ReceivablesAccountId, Label(accounts, item.ReceivablesAccountId), item.IsActive, balance.Owed,
                balance.Deposits, item.CreditLimit - balance.Owed);
        }).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateCustomerCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);

            if (book is null)
            {
                return Fail("Set of books not found.");
            }

            var code = input.Code.Trim().ToUpperInvariant();

            if (await unit.Customers.AnyAsync(item => item.BookId == book.Id && item.Code == code, ct).ConfigureAwait(false))
            {
                return Fail($"Customer code {code} is already used in this set of books.");
            }

            var kind = Enum.Parse<CustomerKind>(input.Kind);
            var role = kind == CustomerKind.Scheme ? PostingRoles.SchemeReceivables : PostingRoles.TradeReceivables;
            var accountId = input.ReceivablesAccountId ?? await RoleAccountAsync(book.Id, role, ct).ConfigureAwait(false);

            if (accountId is null)
            {
                return Fail($"No account is mapped to posting role {role}. Choose the customer's receivables account.");
            }

            if (!await IsControlAccountAsync(book.Id, accountId.Value, AccountType.Asset, ct).ConfigureAwait(false))
            {
                return Fail("A customer's receivables account is an active asset control account of this set of books, such as 1210 Trade receivables.");
            }

            var customer = new Customer(book.Id, code, kind, input.Name, input.KraPin, input.PaymentTermsDays, input.CreditLimit, accountId.Value, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.Customers.CreateAsync(customer, ct).ConfigureAwait(false);
            return await SaveAsync(customer.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(UpdateCustomerCommand request, CancellationToken ct)
    {
        var customer = await unit.Customers.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (customer is null)
        {
            return Fail("Customer not found.");
        }

        var input = request.Request;
        customer.Update(input.Name, input.KraPin, input.PaymentTermsDays, input.CreditLimit, input.IsActive, Actor, Now);
        return await SaveAsync(customer.Id, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<CustomerCreditResponse>> Handle(GetCustomerCreditQuery request, CancellationToken ct)
    {
        var customer = await unit.Customers.FirstOrDefaultAsync(item => item.Id == request.CustomerId, ct).ConfigureAwait(false);

        if (customer is null)
        {
            return AppResponses.Failure<CustomerCreditResponse>("Customer not found.");
        }

        var today = DateOnly.FromDateTime(Now.UtcDateTime);
        var balance = (await CustomerBalancesAsync(customer.BookId, null, false, ct).ConfigureAwait(false)).GetValueOrDefault(customer.Id).Owed;
        var overdue = await unit.CustomerDocuments.ListAsync(query => query.Where(item => item.CustomerId == customer.Id
            && item.Kind == CustomerDocumentKind.Invoice && item.DueDate < today), ct).ConfigureAwait(false);

        var settled = await SettledOnInvoicesAsync(customer.BookId, [.. overdue.Select(item => item.Id)], null, ct).ConfigureAwait(false);
        var reason = customer.CreditError(balance, request.Amount);

        return AppResponses.Success(new CustomerCreditResponse(customer.Id, customer.Code, customer.CreditLimit, balance,
            overdue.Sum(item => item.Total - settled.GetValueOrDefault(item.Id)), request.Amount, reason is null, reason));
    }

    public async Task<AppResponse<IReadOnlyList<CustomerDocumentResponse>>> Handle(GetCustomerDocumentsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<CustomerDocumentResponse>>("Set of books not found.");
        }

        var kind = request.Kind is null ? (CustomerDocumentKind?)null : Enum.Parse<CustomerDocumentKind>(request.Kind);
        var settled = SettledInvoices(request.BookId, null);
        var used = UsedSources(request.BookId, null);
        var rows = await unit.CustomerDocuments.ListAsync(query => query
            .Where(item => item.BookId == request.BookId && (request.CustomerId == null || item.CustomerId == request.CustomerId)
                && (kind == null || item.Kind == kind))
            .Where(item => !request.OpenOnly || (item.Kind == CustomerDocumentKind.Invoice
                ? item.Total > settled.Where(row => row.InvoiceId == item.Id).Sum(row => row.Amount)
                : item.Total > used.Where(row => row.SourceId == item.Id).Sum(row => row.Amount)))
            .OrderByDescending(item => item.DocumentDate).ThenByDescending(item => item.CreatedAt).Take(ReceivablesListLimit), ct).ConfigureAwait(false);

        var customers = await CustomerNamesAsync(rows.Select(item => item.CustomerId), ct).ConfigureAwait(false);
        var originalIds = rows.Where(item => item.OriginalDocumentId.HasValue).Select(item => item.OriginalDocumentId!.Value).Distinct().ToArray();
        var originals = (await unit.CustomerDocuments.ListAsync(query => query.Where(item => originalIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => item.Reference);

        var onInvoices = await SettledOnInvoicesAsync(request.BookId, [.. rows.Where(item => item.Kind == CustomerDocumentKind.Invoice).Select(item => item.Id)],
            null, ct).ConfigureAwait(false);

        var fromCredits = await UsedFromSourcesAsync(request.BookId, [.. rows.Where(item => item.Kind == CustomerDocumentKind.CreditNote).Select(item => item.Id)],
            null, ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<CustomerDocumentResponse>>(rows.Select(item =>
        {
            var allocated = (item.Kind == CustomerDocumentKind.Invoice ? onInvoices : fromCredits).GetValueOrDefault(item.Id);
            return new CustomerDocumentResponse(item.Id, item.BookId, item.CustomerId, customers.GetValueOrDefault(item.CustomerId, ""),
                item.Kind.ToString(), item.Reference, item.DocumentDate, item.DueDate, item.PostingDate, item.OriginalDocumentId,
                item.OriginalDocumentId is { } original ? originals.GetValueOrDefault(original) : null, item.Total, allocated,
                item.Total - allocated, item.JournalId);
        }).ToArray());
    }

    private async Task<bool> IsControlAccountAsync(Guid bookId, Guid accountId, AccountType type, CancellationToken ct)
    {
        var account = (await AccountsAsync(bookId, [accountId], ct).ConfigureAwait(false)).GetValueOrDefault(accountId);
        return account is { IsControl: true, AcceptsPostings: true } && account.Type == type;
    }

    private async Task<Dictionary<Guid, string>> CustomerNamesAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var keys = ids.Distinct().ToArray();
        return (await unit.Customers.ListAsync(query => query.Where(item => keys.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => $"{item.Code} {item.Name}");
    }

    /// <summary>Allocations that count: those whose receipt is posted, and every credit note's, optionally only up to a date.</summary>
    private IQueryable<CustomerAllocation> SettledInvoices(Guid bookId, DateOnly? asAt)
    {
        var posted = unit.CustomerReceipts.FindAll().Where(item => item.BookId == bookId && item.Status == ReceivablesStatus.Posted)
            .Select(item => item.Id);

        return unit.CustomerAllocations.FindAll().Where(item => item.BookId == bookId && (asAt == null || item.EffectiveDate <= asAt)
            && (item.Source == CustomerAllocationSource.CreditNote || posted.Contains(item.SourceId)));
    }

    /// <summary>What has been taken from each receipt, deposit or credit note: allocations that count, and posted refunds.</summary>
    private IQueryable<UsedCredit> UsedSources(Guid bookId, DateOnly? asAt)
    {
        var refunds = unit.CustomerReceipts.FindAll().Where(item => item.BookId == bookId && item.Status == ReceivablesStatus.Posted
                && item.RefundOfId != null && (asAt == null || item.ReceiptDate <= asAt))
            .Select(item => new UsedCredit { SourceId = item.RefundOfId!.Value, Amount = item.Amount });

        return SettledInvoices(bookId, asAt).Select(item => new UsedCredit { SourceId = item.SourceId, Amount = item.Amount }).Concat(refunds);
    }

    private async Task<Dictionary<Guid, decimal>> SettledOnInvoicesAsync(Guid bookId, Guid[] invoiceIds, DateOnly? asAt, CancellationToken ct)
    {
        if (invoiceIds.Length == 0)
        {
            return [];
        }

        var settled = SettledInvoices(bookId, asAt);
        var rows = await unit.CustomerAllocations.ListAsync(_ => settled.Where(item => invoiceIds.Contains(item.InvoiceId))
            .GroupBy(item => item.InvoiceId).Select(group => new { Id = group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);

        return rows.ToDictionary(item => item.Id, item => item.Amount);
    }

    private async Task<Dictionary<Guid, decimal>> UsedFromSourcesAsync(Guid bookId, Guid[] sourceIds, DateOnly? asAt, CancellationToken ct)
    {
        if (sourceIds.Length == 0)
        {
            return [];
        }

        var used = UsedSources(bookId, asAt);
        var rows = await unit.CustomerAllocations.ListAsync(_ => used.Where(item => sourceIds.Contains(item.SourceId))
            .GroupBy(item => item.SourceId).Select(group => new { Id = group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);

        return rows.ToDictionary(item => item.Id, item => item.Amount);
    }

    /// <summary>
    /// What each customer owes and what is held for them as deposits, from posted documents, optionally on a date. Sales that reached
    /// the ledger late count from their own date, or from their posting date when the result is compared with the ledger.
    /// </summary>
    private async Task<Dictionary<Guid, CustomerBalance>> CustomerBalancesAsync(Guid bookId, DateOnly? asAt, bool byPostingDate, CancellationToken ct)
    {
        var documents = await unit.CustomerDocuments.ListAsync(query => query
            .Where(item => item.BookId == bookId && (asAt == null || (byPostingDate ? item.PostingDate : item.DocumentDate) <= asAt))
            .GroupBy(item => new { item.CustomerId, item.Kind })
            .Select(group => new { group.Key.CustomerId, group.Key.Kind, Amount = group.Sum(item => item.Total) }), ct).ConfigureAwait(false);

        var customers = unit.Customers.FindAll();
        var receipts = await unit.CustomerReceipts.ListAsync(query => query
            .Where(item => item.BookId == bookId && item.Status == ReceivablesStatus.Posted && (asAt == null || item.ReceiptDate <= asAt))
            .Join(customers, item => item.CustomerId, customer => customer.Id,
                (item, customer) => new { item.CustomerId, item.Amount, Refund = item.Kind == CustomerReceiptKind.Refund, OnAccount = item.CreditAccountId == customer.ReceivablesAccountId })
            .GroupBy(item => new { item.CustomerId, item.Refund, item.OnAccount })
            .Select(group => new { group.Key.CustomerId, group.Key.Refund, group.Key.OnAccount, Amount = group.Sum(item => item.Amount) }), ct)
            .ConfigureAwait(false);

        var depositsUsed = await unit.CustomerAllocations.ListAsync(query => query
            .Where(item => item.BookId == bookId && item.JournalId != null && (asAt == null || item.EffectiveDate <= asAt))
            .GroupBy(item => item.CustomerId)
            .Select(group => new { CustomerId = group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);

        var balances = new Dictionary<Guid, CustomerBalance>();

        void Move(Guid customerId, decimal owed, decimal deposits)
        {
            var current = balances.GetValueOrDefault(customerId);
            balances[customerId] = new CustomerBalance(current.Owed + owed, current.Deposits + deposits);
        }

        foreach (var row in documents)
        {
            Move(row.CustomerId, row.Kind == CustomerDocumentKind.Invoice ? row.Amount : -row.Amount, 0m);
        }

        foreach (var row in receipts)
        {
            var received = row.Refund ? -row.Amount : row.Amount;
            Move(row.CustomerId, row.OnAccount ? -received : 0m, row.OnAccount ? 0m : received);
        }

        foreach (var row in depositsUsed)
        {
            Move(row.CustomerId, -row.Amount, -row.Amount);
        }

        return balances;
    }

    private readonly record struct CustomerBalance(decimal Owed, decimal Deposits);

    private sealed class UsedCredit
    {
        public Guid SourceId
        {
            get; init;
        }
        public decimal Amount
        {
            get; init;
        }
    }
}
