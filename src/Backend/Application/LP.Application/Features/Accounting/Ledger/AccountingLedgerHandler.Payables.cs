using LP.Application.Features.Accounting.Payables;
using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Features.Accounting.Payables.Entities;
using LP.Domain.Features.Accounting.Payables.Enums;
using LP.Domain.Features.Accounting.Tax;
using LP.Domain.Features.Accounting.Tax.Entities;
using LP.Domain.Features.Accounting.Tax.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using MediatR;

namespace LP.Application.Features.Accounting.Ledger;

/// <summary>
/// Payables (M13.4): supplier accounts, expense invoices and credit notes, supplier payments and their allocation to invoices.
/// Every document is prepared by one person and posted by another, through the same journal path as the rest of the ledger.
/// </summary>
internal sealed partial class AccountingLedgerHandler :
    IRequestHandler<GetSuppliersQuery, AppResponse<IReadOnlyList<SupplierResponse>>>,
    IRequestHandler<CreateSupplierCommand, AppResponse<Guid>>,
    IRequestHandler<UpdateSupplierCommand, AppResponse<Guid>>,
    IRequestHandler<GetSupplierDocumentsQuery, AppResponse<IReadOnlyList<SupplierDocumentResponse>>>,
    IRequestHandler<GetSupplierDocumentQuery, AppResponse<SupplierDocumentResponse>>,
    IRequestHandler<CreateSupplierInvoiceCommand, AppResponse<Guid>>,
    IRequestHandler<CreateSupplierCreditNoteCommand, AppResponse<Guid>>,
    IRequestHandler<PostSupplierDocumentCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardSupplierDocumentCommand, AppResponse<Guid>>,
    IRequestHandler<GetSupplierPaymentsQuery, AppResponse<IReadOnlyList<SupplierPaymentResponse>>>,
    IRequestHandler<CreateSupplierPaymentCommand, AppResponse<Guid>>,
    IRequestHandler<PostSupplierPaymentCommand, AppResponse<Guid>>,
    IRequestHandler<DiscardSupplierPaymentCommand, AppResponse<Guid>>,
    IRequestHandler<AllocateSupplierCreditCommand, AppResponse<Guid>>,
    IRequestHandler<GetAgedPayablesQuery, AppResponse<AgedPayablesResponse>>,
    IRequestHandler<GetSupplierStatementQuery, AppResponse<SupplierStatementResponse>>,
    IRequestHandler<GetPayablesReconciliationQuery, AppResponse<PayablesReconciliationResponse>>
{
    private const int PayablesListLimit = 200;

    public async Task<AppResponse<IReadOnlyList<SupplierResponse>>> Handle(GetSuppliersQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<SupplierResponse>>("Set of books not found.");
        }

        var suppliers = await unit.Suppliers.ListAsync(query => query.Where(item => item.BookId == request.BookId).OrderBy(item => item.Code), ct)
            .ConfigureAwait(false);
        var balances = await SupplierBalancesAsync(request.BookId, null, ct).ConfigureAwait(false);
        var accounts = await AccountsAsync(request.BookId, suppliers.Select(item => item.PayablesAccountId), ct).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<SupplierResponse>>(suppliers.Select(item => new SupplierResponse(item.Id, item.BookId, item.Code,
            item.Name, item.KraPin, item.PaymentTermsDays, item.DefaultExpenseAccountId, item.PayablesAccountId,
            Label(accounts, item.PayablesAccountId), item.IsActive, balances.GetValueOrDefault(item.Id))).ToArray());
    }

    public Task<AppResponse<Guid>> Handle(CreateSupplierCommand request, CancellationToken ct)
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

            if (await unit.Suppliers.AnyAsync(item => item.BookId == book.Id && item.Code == code, ct).ConfigureAwait(false))
            {
                return Fail($"Supplier code {code} is already used in this set of books.");
            }

            var payablesId = input.PayablesAccountId ?? await RoleAccountAsync(book.Id, PostingRoles.TradePayables, ct).ConfigureAwait(false);

            if (payablesId is null)
            {
                return Fail($"No account is mapped to posting role {PostingRoles.TradePayables}. Choose the supplier's payables account.");
            }

            if (await PayablesAccountErrorAsync(book.Id, payablesId.Value, ct).ConfigureAwait(false) is { } payablesError)
            {
                return Fail(payablesError);
            }

            if (await ExpenseAccountErrorAsync(book.Id, input.DefaultExpenseAccountId, ct).ConfigureAwait(false) is { } expenseError)
            {
                return Fail(expenseError);
            }

            var supplier = new Supplier(book.Id, code, input.Name, input.KraPin, input.PaymentTermsDays, input.DefaultExpenseAccountId,
                payablesId.Value, Actor) { TenantId = tenant.TenantId };
            await unit.Suppliers.CreateAsync(supplier, ct).ConfigureAwait(false);
            return await SaveAsync(supplier.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(UpdateSupplierCommand request, CancellationToken ct)
    {
        var supplier = await unit.Suppliers.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (supplier is null)
        {
            return Fail("Supplier not found.");
        }

        var input = request.Request;

        if (await ExpenseAccountErrorAsync(supplier.BookId, input.DefaultExpenseAccountId, ct).ConfigureAwait(false) is { } error)
        {
            return Fail(error);
        }

        supplier.Update(input.Name, input.KraPin, input.PaymentTermsDays, input.DefaultExpenseAccountId, input.IsActive, Actor, Now);
        return await SaveAsync(supplier.Id, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<IReadOnlyList<SupplierDocumentResponse>>> Handle(GetSupplierDocumentsQuery request, CancellationToken ct)
    {
        if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
        {
            return AppResponses.Failure<IReadOnlyList<SupplierDocumentResponse>>("Set of books not found.");
        }

        var kind = request.Kind is null ? (SupplierDocumentKind?)null : Enum.Parse<SupplierDocumentKind>(request.Kind);
        var status = request.Status is null ? (PayablesStatus?)null : Enum.Parse<PayablesStatus>(request.Status);
        var rows = await unit.SupplierDocuments.ListAsync(query => query
            .Where(item => item.BookId == request.BookId && (request.SupplierId == null || item.SupplierId == request.SupplierId)
                && (kind == null || item.Kind == kind) && (status == null || item.Status == status))
            .OrderByDescending(item => item.DocumentDate).ThenByDescending(item => item.CreatedAt).Take(PayablesListLimit), ct).ConfigureAwait(false);
        return AppResponses.Success(await DocumentResponsesAsync(request.BookId, rows, ct).ConfigureAwait(false));
    }

    public async Task<AppResponse<SupplierDocumentResponse>> Handle(GetSupplierDocumentQuery request, CancellationToken ct)
    {
        var row = await unit.SupplierDocuments.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);
        return row is null
            ? AppResponses.Failure<SupplierDocumentResponse>("Supplier document not found.")
            : AppResponses.Success((await DocumentResponsesAsync(row.BookId, [row], ct).ConfigureAwait(false))[0]);
    }

    public Task<AppResponse<Guid>> Handle(CreateSupplierInvoiceCommand request, CancellationToken ct)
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

            var reference = input.SupplierReference.Trim();

            if (await ReferenceUsedAsync(supplier.Id, SupplierDocumentKind.Invoice, reference, ct).ConfigureAwait(false))
            {
                return Fail($"Invoice {reference} from {supplier.Code} is already recorded.");
            }

            var due = input.DueDate ?? input.InvoiceDate.AddDays(supplier.PaymentTermsDays);
            var document = new SupplierDocument(book.Id, supplier.Id, SupplierDocumentKind.Invoice, reference, input.EtimsInvoiceNumber,
                input.InvoiceDate, due, input.Narration, null, Actor) { TenantId = tenant.TenantId };
            return await AddLinesAndCreateAsync(book, document, input.Lines, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(CreateSupplierCreditNoteCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var located = await unit.SupplierDocuments.FirstOrDefaultAsync(item => item.Id == input.OriginalInvoiceId, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Original invoice not found.");
        }

        return await WriteAsync(located.BookId, async () =>
        {
            var original = await unit.SupplierDocuments.FindByIdAsync(input.OriginalInvoiceId, ct).ConfigureAwait(false);

            if (original is null || original.Kind != SupplierDocumentKind.Invoice || original.Status != PayablesStatus.Posted)
            {
                return Fail("A credit note corrects a posted supplier invoice.");
            }

            if (input.CreditDate < original.DocumentDate)
            {
                return Fail($"The credit note cannot be dated before invoice {original.SupplierReference} ({original.DocumentDate:yyyy-MM-dd}).");
            }

            var reference = input.SupplierReference.Trim();

            if (await ReferenceUsedAsync(original.SupplierId, SupplierDocumentKind.CreditNote, reference, ct).ConfigureAwait(false))
            {
                return Fail($"Credit note {reference} from this supplier is already recorded.");
            }

            var book = await BookAsync(original.BookId, ct).ConfigureAwait(false);
            var document = new SupplierDocument(original.BookId, original.SupplierId, SupplierDocumentKind.CreditNote, reference,
                input.EtimsInvoiceNumber, input.CreditDate, input.CreditDate, input.Narration, original.Id, Actor) { TenantId = tenant.TenantId };
            var credited = await CreditedAsync(original.Id, ct).ConfigureAwait(false);
            return await AddLinesAndCreateAsync(book!, document, input.Lines, ct, original.Total - credited).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(PostSupplierDocumentCommand request, CancellationToken ct)
    {
        var located = await unit.SupplierDocuments.FirstOrDefaultAsync(item => item.Id == request.Id, ct).ConfigureAwait(false);

        if (located is null)
        {
            return Fail("Supplier document not found.");
        }

        return await unit.ExecuteInTransactionAsync(async () =>
        {
            await unit.LockBookAsync(located.BookId, ct).ConfigureAwait(false);
            var document = await unit.SupplierDocuments.FindByIdAsync(request.Id, ct).ConfigureAwait(false);
            var name = located.Kind == SupplierDocumentKind.Invoice ? "supplier invoice" : "supplier credit note";

            if (document is null || document.Status != PayablesStatus.Draft)
            {
                return Fail($"Only a draft {name} can be posted.");
            }

            if (!document.CanPost(Actor))
            {
                return Fail($"A {name} must be posted by someone other than the person who prepared it.");
            }

            var book = await BookAsync(document.BookId, ct).ConfigureAwait(false);
            var supplier = await unit.Suppliers.FindByIdAsync(document.SupplierId, ct).ConfigureAwait(false);
            var check = await PriceLinesAsync(book!, document.DocumentDate,
                document.Lines.OrderBy(line => line.LineNumber).Select(line => new SupplierDocumentLineRequest(line.AccountId, line.BranchId,
                    line.Description, line.NetAmount, line.TaxCodeId)).ToArray(), ct).ConfigureAwait(false);

            if (check.Error is not null)
            {
                return Fail(check.Error);
            }

            if (!check.Taxes.SequenceEqual(document.Lines.OrderBy(line => line.LineNumber).Select(line => line.Tax)))
            {
                return Fail("The tax on this draft no longer matches the rates in force on its date. Discard it and enter it again.");
            }

            SupplierDocument? original = null;
            decimal originalOpen = 0;

            if (document.Kind == SupplierDocumentKind.CreditNote)
            {
                original = await unit.SupplierDocuments.FindByIdAsync(document.OriginalDocumentId!.Value, ct).ConfigureAwait(false);
                var postedCredit = await CreditedAsync(original!.Id, ct, document.Id, postedOnly: true).ConfigureAwait(false);

                if (postedCredit + document.Total > original.Total)
                {
                    return Fail($"Invoice {original.SupplierReference} has {original.Total - postedCredit:0.00} left to credit; this credit note is {document.Total:0.00}.");
                }

                originalOpen = original.Total - (await AppliedToInvoicesAsync(document.BookId, [original.Id], null, ct).ConfigureAwait(false))
                    .GetValueOrDefault(original.Id);
            }

            var vatInput = document.RecoverableTax > 0 ? await RoleAccountAsync(document.BookId, PostingRoles.VatInput, ct).ConfigureAwait(false) : null;

            if (document.RecoverableTax > 0 && vatInput is null)
            {
                return Fail($"No account is mapped to posting role {PostingRoles.VatInput}.");
            }

            var invoice = document.Kind == SupplierDocumentKind.Invoice;
            var lines = new List<LedgerLine>();

            foreach (var line in document.Lines.OrderBy(line => line.LineNumber))
            {
                lines.Add(invoice
                    ? new LedgerLine(line.AccountId, line.BranchId, line.Cost, 0m, line.Description, line.Tax)
                    : new LedgerLine(line.AccountId, line.BranchId, 0m, line.Cost, line.Description, line.Tax));
            }

            if (vatInput is { } vatAccount)
            {
                lines.Add(invoice ? new LedgerLine(vatAccount, null, document.RecoverableTax, 0m) : new LedgerLine(vatAccount, null, 0m, document.RecoverableTax));
            }

            lines.Add(invoice ? new LedgerLine(supplier!.PayablesAccountId, null, 0m, document.Total) : new LedgerLine(supplier!.PayablesAccountId, null, document.Total, 0m));
            var narration = invoice
                ? $"Supplier invoice {document.SupplierReference} from {supplier.Code} {supplier.Name}"
                : $"Supplier credit note {document.SupplierReference} from {supplier.Code} against invoice {original!.SupplierReference}";
            var posted = await PostLinesAsync(book!, invoice ? JournalSources.SupplierInvoice : JournalSources.SupplierCreditNote,
                document.Id.ToString("D"), document.DocumentDate, Clip(narration, 500), lines, false, ct).ConfigureAwait(false);

            if (!posted.IsSuccess)
            {
                return posted;
            }

            document.MarkPosted(posted.Data, Actor, Now);

            // A credit note settles its own invoice first; anything beyond what is still open stays on the supplier as credit.
            if (original is not null && Math.Min(document.Total, originalOpen) is var settle and > 0)
            {
                await unit.SupplierAllocations.CreateAsync(new SupplierAllocation(document.BookId, document.SupplierId, original.Id,
                    AllocationSource.CreditNote, document.Id, settle, document.DocumentDate, Actor) { TenantId = tenant.TenantId }, ct).ConfigureAwait(false);
            }

            return AppResponses.Success(document.Id);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(DiscardSupplierDocumentCommand request, CancellationToken ct)
    {
        var row = await unit.SupplierDocuments.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

        if (row is null)
        {
            return Fail("Supplier document not found.");
        }

        return row.Discard(Actor, Now) ? await SaveAsync(row.Id, ct).ConfigureAwait(false) : Fail("Only a draft supplier document can be discarded.");
    }

    /// <summary>Prices the lines, checks them against the book and saves the draft. A credit note may not exceed what is left to credit.</summary>
    private async Task<AppResponse<Guid>> AddLinesAndCreateAsync(AccountingBook book, SupplierDocument document,
        IReadOnlyList<SupplierDocumentLineRequest> lines, CancellationToken ct, decimal? creditLimit = null)
    {
        var priced = await PriceLinesAsync(book, document.DocumentDate, lines, ct).ConfigureAwait(false);

        if (priced.Error is not null)
        {
            return Fail(priced.Error);
        }

        for (var index = 0; index < lines.Count; index++)
        {
            document.AddLine(lines[index].AccountId, lines[index].BranchId, lines[index].Description, priced.Taxes[index]);
        }

        if (creditLimit is { } limit && document.Total > limit)
        {
            return Fail($"The original invoice has {limit:0.00} left to credit; this credit note is {document.Total:0.00}.");
        }

        // KRA allows input VAT only on an invoice transmitted through eTIMS, so its number is required to claim it.
        if (document.RecoverableTax > 0 && document.EtimsInvoiceNumber is null)
        {
            return Fail("Enter the supplier's eTIMS invoice number to claim input VAT, or use a tax code whose input tax is not claimable.");
        }

        var period = await ChoosePeriodAsync(book.Id, document.DocumentDate, false, false, ct).ConfigureAwait(false);

        if (period.Error is not null)
        {
            return Fail(period.Error);
        }

        await unit.SupplierDocuments.CreateAsync(document, ct).ConfigureAwait(false);
        return await SaveAsync(document.Id, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Works out each line's input tax from the rate in force on the document date and checks the line's account and branch.
    /// Supplier lines may not post to a control account: stock invoices wait for goods receipts (M12).
    /// </summary>
    private async Task<(TaxSnapshot[] Taxes, string? Error)> PriceLinesAsync(AccountingBook book, DateOnly date,
        IReadOnlyList<SupplierDocumentLineRequest> lines, CancellationToken ct)
    {
        var accounts = await AccountsAsync(book.Id, lines.Select(line => line.AccountId), ct).ConfigureAwait(false);
        var branches = await ActiveBranchesAsync(book, ct).ConfigureAwait(false);

        if (LineError(lines.Select(line => (line.AccountId, line.BranchId)).ToArray(), accounts, branches, true) is { } lineError)
        {
            return ([], lineError);
        }

        var codeIds = lines.Select(line => line.TaxCodeId).Distinct().ToArray();
        var codes = (await unit.TaxCodes.ListAsync(query => query.Where(code => code.BookId == book.Id && codeIds.Contains(code.Id)), ct)
            .ConfigureAwait(false)).ToDictionary(code => code.Id);
        var rates = await unit.TaxRates.ListAsync(query => query.Where(rate => rate.BookId == book.Id && codeIds.Contains(rate.TaxCodeId)), ct)
            .ConfigureAwait(false);
        var taxes = new TaxSnapshot[lines.Count];

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];

            if (!codes.TryGetValue(line.TaxCodeId, out var code))
            {
                return ([], "Each line needs a tax code of this set of books.");
            }

            if (!code.IsActive)
            {
                return ([], $"Tax code {code.Code} is inactive.");
            }

            var rate = TaxRate.InForce(rates.Where(row => row.TaxCodeId == code.Id), date);

            if (rate is null)
            {
                return ([], $"Tax code {code.Code} has no rate in force on {date:yyyy-MM-dd}.");
            }

            taxes[index] = new TaxSnapshot(code.Id, code.Code, TaxDirection.Input, rate.RatePercent, rate.Rounding, line.NetAmount,
                rate.Compute(line.NetAmount), code.InputRecoverable, null);
        }

        return (taxes, null);
    }

    private Task<bool> ReferenceUsedAsync(Guid supplierId, SupplierDocumentKind kind, string reference, CancellationToken ct)
    {
        return unit.SupplierDocuments.AnyAsync(item => item.SupplierId == supplierId && item.Kind == kind && item.SupplierReference == reference
            && item.Status != PayablesStatus.Discarded, ct);
    }

    /// <summary>What is already credited against an invoice: live credit notes (drafts too, so two drafts cannot over-credit it).</summary>
    private async Task<decimal> CreditedAsync(Guid invoiceId, CancellationToken ct, Guid? except = null, bool postedOnly = false)
    {
        var notes = await unit.SupplierDocuments.ListAsync(query => query.Where(item => item.OriginalDocumentId == invoiceId
            && item.Id != except && (postedOnly ? item.Status == PayablesStatus.Posted : item.Status != PayablesStatus.Discarded)), ct)
            .ConfigureAwait(false);
        return notes.Sum(item => item.Total);
    }

    private async Task<Guid?> RoleAccountAsync(Guid bookId, string role, CancellationToken ct)
    {
        var mapping = await unit.PostingRoles.FirstOrDefaultAsync(item => item.BookId == bookId && item.Role == role, ct).ConfigureAwait(false);
        return mapping?.AccountId;
    }

    private async Task<string?> PayablesAccountErrorAsync(Guid bookId, Guid accountId, CancellationToken ct)
    {
        var account = (await AccountsAsync(bookId, [accountId], ct).ConfigureAwait(false)).GetValueOrDefault(accountId);
        return account is null || account.Type != AccountType.Liability || !account.IsControl || !account.AcceptsPostings
            ? "A supplier's payables account is an active liability control account of this set of books, such as 2100 Trade payables."
            : null;
    }

    private async Task<string?> ExpenseAccountErrorAsync(Guid bookId, Guid? accountId, CancellationToken ct)
    {
        if (accountId is not { } id)
        {
            return null;
        }

        var account = (await AccountsAsync(bookId, [id], ct).ConfigureAwait(false)).GetValueOrDefault(id);
        return account is null || account.IsControl || !account.AcceptsPostings
            ? "The default expense account is an active account of this set of books that is not a header or control account."
            : null;
    }

    private async Task<IReadOnlyList<SupplierDocumentResponse>> DocumentResponsesAsync(Guid bookId, IReadOnlyList<SupplierDocument> rows,
        CancellationToken ct)
    {
        var supplierIds = rows.Select(item => item.SupplierId).Distinct().ToArray();
        var suppliers = (await unit.Suppliers.ListAsync(query => query.Where(item => supplierIds.Contains(item.Id)), ct).ConfigureAwait(false))
            .ToDictionary(item => item.Id);
        var originalIds = rows.Where(item => item.OriginalDocumentId.HasValue).Select(item => item.OriginalDocumentId!.Value).Distinct().ToArray();
        var originals = originalIds.Length == 0
            ? new Dictionary<Guid, string>()
            : (await unit.SupplierDocuments.ListAsync(query => query.Where(item => originalIds.Contains(item.Id)), ct).ConfigureAwait(false))
                .ToDictionary(item => item.Id, item => item.SupplierReference);
        var accounts = await AccountsAsync(bookId, rows.SelectMany(item => item.Lines).Select(line => line.AccountId), ct).ConfigureAwait(false);
        var posted = rows.Where(item => item.Status == PayablesStatus.Posted).ToArray();
        var toInvoices = await AppliedToInvoicesAsync(bookId, posted.Where(item => item.Kind == SupplierDocumentKind.Invoice).Select(item => item.Id).ToArray(),
            null, ct).ConfigureAwait(false);
        var fromCredits = await AppliedFromSourcesAsync(bookId, posted.Where(item => item.Kind == SupplierDocumentKind.CreditNote).Select(item => item.Id).ToArray(),
            null, ct).ConfigureAwait(false);
        var names = await NamesAsync(rows.SelectMany(item => new[] { item.CreatedBy, item.PostedBy }), ct).ConfigureAwait(false);

        return rows.Select(item =>
        {
            var allocated = item.Kind == SupplierDocumentKind.Invoice ? toInvoices.GetValueOrDefault(item.Id) : fromCredits.GetValueOrDefault(item.Id);
            var supplier = suppliers.GetValueOrDefault(item.SupplierId);
            return new SupplierDocumentResponse(item.Id, item.BookId, item.SupplierId, supplier is null ? "" : $"{supplier.Code} {supplier.Name}",
                item.Kind.ToString(), item.SupplierReference, item.EtimsInvoiceNumber, item.DocumentDate, item.DueDate, item.Narration,
                item.OriginalDocumentId, item.OriginalDocumentId is { } original ? originals.GetValueOrDefault(original) : null, item.NetAmount,
                item.TaxAmount, item.RecoverableTax, item.Total, allocated, item.Status == PayablesStatus.Posted ? item.Total - allocated : 0m,
                item.Status.ToString(), item.CreatedBy, names[item.CreatedBy], item.CreatedAt, item.PostedBy, Name(names, item.PostedBy),
                item.PostedAt, item.JournalId,
                item.Lines.OrderBy(line => line.LineNumber).Select(line => new SupplierDocumentLineResponse(line.LineNumber, line.AccountId,
                    Label(accounts, line.AccountId), line.BranchId, line.Description, line.NetAmount, line.TaxCodeId, line.TaxCode,
                    line.TaxRatePercent, line.TaxAmount, line.TaxRecoverable)).ToArray());
        }).ToArray();
    }

    private static string Label(Dictionary<Guid, LedgerAccount> accounts, Guid id)
    {
        return accounts.TryGetValue(id, out var account) ? $"{account.Code} {account.Name}" : "";
    }
}
