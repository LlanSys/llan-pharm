using LP.Application.Features.Accounting.Payables;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<IReadOnlyList<SupplierPaymentResponse>>> Handle(GetSupplierPaymentsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<SupplierPaymentResponse>>("Set of books not found.");
        }

        var rows = await unit.SupplierPayments.ListAsync(query => query
            .Where(item => item.BookId == request.BookId && (request.SupplierId == null || item.SupplierId == request.SupplierId))
            .OrderByDescending(item => item.PaymentDate).ThenByDescending(item => item.CreatedAt).Take(PayablesListLimit), ct).ConfigureAwait(false);

        var ids = rows.Select(item => item.Id).ToArray();
        var allocations = await unit.SupplierAllocations.ListAsync(query => query.Where(item => item.Source == AllocationSource.Payment
            && ids.Contains(item.SourceId)).OrderBy(item => item.CreatedAt), ct).ConfigureAwait(false);

        var invoiceIds = allocations.Select(item => item.InvoiceId).Distinct().ToArray();
        var invoices = (await unit.SupplierDocuments.ListAsync(query => query.Where(item => invoiceIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id, item => item.SupplierReference);

        var supplierIds = rows.Select(item => item.SupplierId).Distinct().ToArray();
        var suppliers = (await unit.Suppliers.ListAsync(query => query.Where(item => supplierIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id);

        var accounts = await AccountsAsync(request.BookId, rows.Select(item => item.PaymentAccountId), ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);

        return AppResponses.Success<IReadOnlyList<SupplierPaymentResponse>>(rows.Select(item =>
        {
            var own = allocations.Where(allocation => allocation.SourceId == item.Id).ToArray();
            var applied = item.Status == PayablesStatus.Posted;
            var allocated = item.Status == PayablesStatus.Discarded ? 0m : own.Sum(allocation => allocation.Amount);
            var supplier = suppliers.GetValueOrDefault(item.SupplierId);
            return new SupplierPaymentResponse(item.Id, item.BookId, item.SupplierId, supplier is null ? "" : $"{supplier.Code} {supplier.Name}",
                item.PaymentAccountId, Label(accounts, item.PaymentAccountId), item.BranchId, item.PaymentDate, item.Reference, item.Amount,
                allocated, item.Status == PayablesStatus.Discarded ? 0m : item.Amount - allocated, item.Status.ToString(), item.CreatedBy,
                names[item.CreatedBy], item.CreatedAt, item.PostedBy, Name(names, item.PostedBy), item.PostedAt, item.JournalId,
                own.Select(allocation => new SupplierAllocationResponse(allocation.Id, allocation.InvoiceId, invoices.GetValueOrDefault(allocation.InvoiceId, ""),
                    allocation.Source.ToString(), allocation.SourceId, item.Reference, allocation.Amount, allocation.EffectiveDate, applied,
                    allocation.CreatedBy, allocation.CreatedAt)).ToArray());
        }).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateSupplierPaymentCommand request, CancellationToken ct)
    {
        var input = request.Request;
        return WriteAsync(input.BookId, async () =>
        {
            var book = await BookAsync(input.BookId, ct).ConfigureAwait(false);
            var supplier = await unit.Suppliers.FirstOrDefaultAsync(item => item.Id == input.SupplierId && item.BookId == input.BookId, ct)
                .ConfigureAwait(false);

            if (book is null || supplier is null)
            {
                return Fail("Choose a supplier of this set of books.");
            }

            if (!supplier.IsActive)
            {
                return Fail($"Supplier {supplier.Code} is inactive.");
            }

            if (await PaymentAccountErrorAsync(book, input.PaymentAccountId, input.BranchId, ct).ConfigureAwait(false) is { } accountError)
            {
                return Fail(accountError);
            }

            var period = await ChoosePeriodAsync(book.Id, input.PaymentDate, false, false, ct).ConfigureAwait(false);

            if (period.Error is not null)
            {
                return Fail(period.Error);
            }

            var planned = input.Allocations.ToDictionary(line => line.InvoiceId, line => line.Amount);

            if (await AllocationErrorAsync(book.Id, supplier.Id, planned, ct).ConfigureAwait(false) is { } allocationError)
            {
                return Fail(allocationError);
            }

            var payment = new SupplierPayment(book.Id, supplier.Id, input.PaymentAccountId, input.BranchId, input.PaymentDate, input.Reference,
                input.Amount, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.SupplierPayments.CreateAsync(payment, ct).ConfigureAwait(false);
            var invoiceIds = planned.Keys.ToArray();
            var invoiceDates = (await unit.SupplierDocuments.ListAsync(query => query.Where(item => invoiceIds.Contains(item.Id)), ct).ConfigureAwait(false))
                .ToDictionary(item => item.Id, item => item.DocumentDate);

            foreach (var (invoiceId, amount) in planned)
            {
                var effective = invoiceDates[invoiceId] > payment.PaymentDate ? invoiceDates[invoiceId] : payment.PaymentDate;
                await unit.SupplierAllocations.CreateAsync(new SupplierAllocation(book.Id, supplier.Id, invoiceId, AllocationSource.Payment,
                    payment.Id, amount, effective, Actor)
                {
                    TenantId = tenant.TenantId
                }, ct).ConfigureAwait(false);
            }

            return await SaveAsync(payment.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(PostSupplierPaymentCommand request, CancellationToken ct)
    {
        var located = await unit.SupplierPayments.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Supplier payment not found.");
        }

        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(located.BookId, ct).ConfigureAwait(false);
            var payment = await unit.SupplierPayments.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (payment is null || payment.Status != PayablesStatus.Draft)
            {
                return Fail("Only a draft supplier payment can be posted.");
            }

            if (!payment.CanPost(Actor))
            {
                return Fail("A supplier payment must be posted by someone other than the person who prepared it.");
            }

            var book = await BookAsync(payment.BookId, ct).ConfigureAwait(false);
            var supplier = await unit.Suppliers.FindByIdAsync(payment.SupplierId, ct).ConfigureAwait(false);

            if (await PaymentAccountErrorAsync(book!, payment.PaymentAccountId, payment.BranchId, ct).ConfigureAwait(false) is { } accountError)
            {
                return Fail(accountError);
            }

            // Invoices may have been settled by something else since the draft was prepared.
            var planned = (await unit.SupplierAllocations.ListAsync(query => query.Where(item => item.Source == AllocationSource.Payment
                && item.SourceId == payment.Id), ct).ConfigureAwait(false)).ToDictionary(item => item.InvoiceId, item => item.Amount);

            if (await AllocationErrorAsync(payment.BookId, payment.SupplierId, planned, ct).ConfigureAwait(false) is { } allocationError)
            {
                return Fail(allocationError + " Discard this payment and prepare it again.");
            }

            LedgerLine[] lines =
            [
                new(supplier!.PayablesAccountId, null, payment.Amount, 0m),
                new(payment.PaymentAccountId, payment.BranchId, 0m, payment.Amount)
            ];

            var posted = await PostLinesAsync(book!, JournalSources.SupplierPayment, payment.Id.ToString("D"), payment.PaymentDate,
                Clip($"Payment {payment.Reference} to {supplier.Code} {supplier.Name}", 500), lines, false, ct).ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            payment.MarkPosted(posted.Data, Actor, Now);
            return AppResponses.Success(payment.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardSupplierPaymentCommand request, CancellationToken ct)
    {
        var row = await unit.SupplierPayments.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Supplier payment not found.");
        }

        // Its planned allocations stay on record and never count: only a posted payment settles invoices.
        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft supplier payment can be discarded.");
    }

    public async Task<AppResponse<Guid>> Handle(AllocateSupplierCreditCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var payment = await unit.SupplierPayments.FirstOrDefaultAsync(item => item.Id == input.SourceId, ct).ConfigureAwait(false);
        var credit = payment is null
            ? await unit.SupplierDocuments.FirstOrDefaultAsync(item => item.Id == input.SourceId && item.Kind == SupplierDocumentKind.CreditNote, ct)
                .ConfigureAwait(false)
            : null;

        if ((payment is null && credit is null) || (payment?.Status ?? credit!.Status) != PayablesStatus.Posted)
        {
            return Fail("Allocate from a posted supplier payment or credit note.");
        }

        var bookId = payment?.BookId ?? credit!.BookId;
        var supplierId = payment?.SupplierId ?? credit!.SupplierId;
        var sourceDate = payment?.PaymentDate ?? credit!.DocumentDate;
        var sourceTotal = payment?.Amount ?? credit!.Total;

        return await WriteAsync(bookId, async () =>
        {
            var invoice = await unit.SupplierDocuments.FirstOrDefaultAsync(item => item.Id == input.InvoiceId, ct).ConfigureAwait(false);

            if (invoice is null || invoice.Kind != SupplierDocumentKind.Invoice || invoice.Status != PayablesStatus.Posted
                || invoice.SupplierId != supplierId)
            {
                return Fail("Allocate to a posted invoice of the same supplier.");
            }

            if (input.Date < sourceDate || input.Date < invoice.DocumentDate)
            {
                return Fail("An allocation cannot be dated before the invoice or the payment or credit note it uses.");
            }

            var used = (await AppliedFromSourcesAsync(bookId, [input.SourceId], null, ct).ConfigureAwait(false)).GetValueOrDefault(input.SourceId);

            if (input.Amount > sourceTotal - used)
            {
                return Fail($"Only {sourceTotal - used:0.00} of this {(payment is null ? "credit note" : "payment")} is unallocated.");
            }

            if (await AllocationErrorAsync(bookId, supplierId, new Dictionary<Guid, decimal> { [invoice.Id] = input.Amount }, ct)
                .ConfigureAwait(false) is { } error)
            {
                return Fail(error);
            }

            var allocation = new SupplierAllocation(bookId, supplierId, invoice.Id,
                payment is null ? AllocationSource.CreditNote : AllocationSource.Payment, input.SourceId, input.Amount, input.Date, Actor)
            {
                TenantId = tenant.TenantId
            };

            await unit.SupplierAllocations.CreateAsync(allocation, ct).ConfigureAwait(false);
            return await SaveAsync(allocation.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    /// <summary>Each planned amount goes to a posted invoice of the supplier and is no more than what is still open on it.</summary>
    private async Task<string?> AllocationErrorAsync(Guid bookId, Guid supplierId, IReadOnlyDictionary<Guid, decimal> planned, CancellationToken ct)
    {
        if (planned.Count == 0)
        {
            return null;
        }

        var ids = planned.Keys.ToArray();
        var invoices = await unit.SupplierDocuments.ListAsync(query => query.Where(item => ids.Contains(item.Id)), ct).ConfigureAwait(false);

        if (invoices.Count != ids.Length || invoices.Any(item => item.BookId != bookId || item.SupplierId != supplierId
            || item.Kind != SupplierDocumentKind.Invoice || item.Status != PayablesStatus.Posted))
        {
            return "Allocate only to posted invoices of this supplier.";
        }

        var applied = await AppliedToInvoicesAsync(bookId, ids, null, ct).ConfigureAwait(false);
        var over = invoices.FirstOrDefault(item => planned[item.Id] > item.Total - applied.GetValueOrDefault(item.Id));
        return over is null
            ? null
            : $"Invoice {over.SupplierReference} has {over.Total - applied.GetValueOrDefault(over.Id):0.00} open; {planned[over.Id]:0.00} cannot be allocated to it.";
    }

    /// <summary>
    /// Suppliers are paid from, and customers pay into, an active registered cash account. Books that have registered none yet may
    /// use any asset account that is not a control account, with its branch rule met.
    /// </summary>
    private async Task<string?> PaymentAccountErrorAsync(AccountingBook book, Guid accountId, Guid? branchId, CancellationToken ct,
        bool receiving = false)
    {
        var verb = receiving ? "Receive into" : "Pay from";
        var accounts = await AccountsAsync(book.Id, [accountId], ct).ConfigureAwait(false);

        if (accounts.GetValueOrDefault(accountId) is not { Type: AccountType.Asset })
        {
            return $"{verb} a bank, cash or M-Pesa account of this set of books.";
        }

        var registered = await unit.CashAccounts.ListAsync(query => query.Where(item => item.BookId == book.Id), ct).ConfigureAwait(false);

        if (registered.Count > 0 && !RegisteredCash(registered.FindAll(item => item.IsActive), accountId, branchId))
        {
            return $"{verb} an active registered cash account, with its branch when it has one.";
        }

        return LineError([(accountId, branchId)], accounts, await ActiveBranchesAsync(book, ct).ConfigureAwait(false), true);
    }

    /// <summary>
    /// Allocations that count: those whose payment or credit note is posted, optionally only up to a date. Planned allocations of
    /// draft and discarded payments are left out.
    /// </summary>
    private IQueryable<SupplierAllocation> AppliedAllocations(Guid bookId, DateOnly? asAt)
    {
        var payments = unit.SupplierPayments.FindAll().Where(item => item.BookId == bookId && item.Status == PayablesStatus.Posted)
            .Select(item => item.Id);

        var credits = unit.SupplierDocuments.FindAll().Where(item => item.BookId == bookId && item.Kind == SupplierDocumentKind.CreditNote
            && item.Status == PayablesStatus.Posted).Select(item => item.Id);

        return unit.SupplierAllocations.FindAll().Where(item => item.BookId == bookId && (asAt == null || item.EffectiveDate <= asAt)
            && ((item.Source == AllocationSource.Payment && payments.Contains(item.SourceId))
                || (item.Source == AllocationSource.CreditNote && credits.Contains(item.SourceId))));
    }

    private async Task<Dictionary<Guid, decimal>> AppliedToInvoicesAsync(Guid bookId, Guid[] invoiceIds, DateOnly? asAt,
        CancellationToken ct)
    {
        if (invoiceIds.Length == 0)
        {
            return [];
        }

        var ids = invoiceIds;
        var applied = AppliedAllocations(bookId, asAt);
        var rows = await unit.SupplierAllocations.ListAsync(_ => applied.Where(item => ids.Contains(item.InvoiceId))
            .GroupBy(item => item.InvoiceId).Select(group => new { Id = group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);

        return rows.ToDictionary(item => item.Id, item => item.Amount);
    }

    private async Task<Dictionary<Guid, decimal>> AppliedFromSourcesAsync(Guid bookId, Guid[] sourceIds, DateOnly? asAt,
        CancellationToken ct)
    {
        if (sourceIds.Length == 0)
        {
            return [];
        }

        var ids = sourceIds;
        var applied = AppliedAllocations(bookId, asAt);
        var rows = await unit.SupplierAllocations.ListAsync(_ => applied.Where(item => ids.Contains(item.SourceId))
            .GroupBy(item => item.SourceId).Select(group => new { Id = group.Key, Amount = group.Sum(item => item.Amount) }), ct).ConfigureAwait(false);

        return rows.ToDictionary(item => item.Id, item => item.Amount);
    }
}
