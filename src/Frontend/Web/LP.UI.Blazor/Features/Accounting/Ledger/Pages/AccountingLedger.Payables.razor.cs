using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using MudBlazor;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Pages;

/// <summary>
/// Payables: supplier accounts, expense invoices and credit notes, supplier payments and allocations, and the payables reports.
/// One person prepares each document and another posts it; posting is confirmed first because only a new document undoes it.
/// </summary>
public partial class AccountingLedger
{
    private const string PayablesArea = "payables";

    private IReadOnlyList<SupplierResponse> _suppliers = [];
    private IReadOnlyList<SupplierDocumentResponse> _supplierDocuments = [];
    private IReadOnlyList<SupplierPaymentResponse> _supplierPayments = [];
    private IReadOnlyList<CashAccountResponse> _cashAccounts = [];
    private string? _documentStatus;
    private Guid? _openDocumentId;

    private bool _editingSupplier;
    private Guid? _supplierId;
    private string _supplierCode = "";
    private string _supplierName = "";
    private string _supplierPin = "";
    private int _supplierTerms = 30;
    private Guid? _supplierExpenseId;
    private bool _supplierActive = true;

    private bool _enteringDocument;
    private SupplierDocumentResponse? _creditFor;
    private Guid _documentSupplierId;
    private string _documentReference = "";
    private string _documentEtims = "";
    private DateTime? _documentDate;
    private DateTime? _documentDue;
    private string _documentNarration = "";
    private List<DocumentLineInput> _documentLines = [];

    private bool _preparingPayment;
    private Guid _paymentSupplierId;
    private Guid _paymentAccountId;
    private Guid? _paymentBranchId;
    private DateTime? _paymentDate;
    private string _paymentReference = "";
    private decimal _paymentAmount;
    private List<AllocationInput> _paymentAllocations = [];

    private Guid? _allocateSourceId;
    private string _allocateSourceLabel = "";
    private decimal _allocateAvailable;
    private Guid _allocateInvoiceId;
    private decimal _allocateAmount;
    private DateTime? _allocateDate;
    private IReadOnlyList<SupplierDocumentResponse> _allocateInvoices = [];

    private DateTime? _payablesAsAt;
    private AgedPayablesResponse? _agedPayables;
    private PayablesReconciliationResponse? _payablesReconciliation;
    private Guid _statementSupplierId;
    private SupplierStatementResponse? _statement;

    private IEnumerable<AccountResponse> ExpenseAccounts => _accounts.Where(account => account.Type == "Expense" && !account.IsHeader && !account.IsControl
        && account.IsActive);

    /// <summary>Accounts an invoice line can be charged to: expenses first, then the rest (prepayments, equipment, accruals).</summary>
    private IEnumerable<AccountResponse> LineAccounts => ExpenseAccounts.Concat(_accounts.Where(account => account.Type != "Expense" && !account.IsHeader
        && !account.IsControl && account.IsActive));

    /// <summary>Registered cash accounts, or any plain asset account while the book has none registered.</summary>
    private IEnumerable<AccountResponse> PaymentAccounts => _accounts.Where(account => account.Type == "Asset" && !account.IsHeader && !account.IsControl
        && account.IsActive && (_cashAccounts.Count == 0 || _cashAccounts.Any(cash => cash.IsActive && cash.AccountId == account.Id)));

    private IEnumerable<SupplierResponse> ActiveSuppliers => _suppliers.Where(supplier => supplier.IsActive);

    private bool CanPreparePayables => Can("accounting.prepare_payables");

    private async Task LoadPayablesAsync()
    {
        var suppliers = await Api.GetAsync<IReadOnlyList<SupplierResponse>>($"books/{_bookId:D}/suppliers", _lifetime.Token);
        var status = _documentStatus is null ? "" : $"?status={_documentStatus}";
        var documents = await Api.GetAsync<IReadOnlyList<SupplierDocumentResponse>>($"books/{_bookId:D}/supplier-documents{status}", _lifetime.Token);
        var payments = await Api.GetAsync<IReadOnlyList<SupplierPaymentResponse>>($"books/{_bookId:D}/supplier-payments", _lifetime.Token);

        var cash = await Api.GetAsync<IReadOnlyList<CashAccountResponse>>($"books/{_bookId:D}/cash-accounts", _lifetime.Token);

        if (!Accept(suppliers) || !Accept(documents) || !Accept(payments) || !Accept(cash))
        {
            return;
        }

        _suppliers = suppliers.Data ?? [];
        _supplierDocuments = documents.Data ?? [];
        _supplierPayments = payments.Data ?? [];
        _cashAccounts = cash.Data ?? [];
        _payablesAsAt ??= Today;
    }

    private async Task FilterDocumentsAsync(string? status)
    {
        _documentStatus = status;
        await RunAsync(LoadPayablesAsync);
    }

    private void StartSupplier(SupplierResponse? supplier)
    {
        _editingSupplier = true;
        _supplierId = supplier?.Id;
        _supplierCode = supplier?.Code ?? "";
        _supplierName = supplier?.Name ?? "";
        _supplierPin = supplier?.KraPin ?? "";
        _supplierTerms = supplier?.PaymentTermsDays ?? 30;
        _supplierExpenseId = supplier?.DefaultExpenseAccountId;
        _supplierActive = supplier?.IsActive ?? true;
    }

    private async Task SaveSupplierAsync()
    {
        var pin = Text(_supplierPin);

        if (_supplierId is { } id)
        {
            await WriteAsync(() => Api.PutAsync($"suppliers/{id:D}", new UpdateSupplierRequest(_supplierName.Trim(), pin, _supplierTerms,
                _supplierExpenseId, _supplierActive), _lifetime.Token), $"Supplier {_supplierCode} is saved.", async _ =>
            {
                _editingSupplier = false;
                await LoadPayablesAsync();
            });

            return;
        }

        await WriteAsync(() => Api.PostAsync("suppliers", new CreateSupplierRequest(_bookId, _supplierCode.Trim(), _supplierName.Trim(), pin,
            _supplierTerms, _supplierExpenseId, null), _lifetime.Token), $"Supplier {_supplierCode.Trim().ToUpperInvariant()} is added.", async _ =>
        {
            _editingSupplier = false;
            await LoadPayablesAsync();
        });
    }

    private void StartInvoice()
    {
        _enteringDocument = true;
        _creditFor = null;
        _documentSupplierId = ActiveSuppliers.FirstOrDefault()?.Id ?? Guid.Empty;
        _documentReference = "";
        _documentEtims = "";
        _documentDate = Today;
        _documentDue = null;
        _documentNarration = "";
        _documentLines = [NewLine(_documentSupplierId)];
    }

    private void StartCreditNote(SupplierDocumentResponse invoice)
    {
        _enteringDocument = true;
        _creditFor = invoice;
        _documentSupplierId = invoice.SupplierId;
        _documentReference = "";
        _documentEtims = "";
        _documentDate = Today;
        _documentDue = null;
        _documentNarration = $"Credit against invoice {invoice.SupplierReference}";
        _documentLines = invoice.Lines.Select(line => new DocumentLineInput
        {
            AccountId = line.AccountId,
            BranchId = line.BranchId,
            Description = line.Description,
            TaxCodeId = line.TaxCodeId
        }).ToList();
    }

    private DocumentLineInput NewLine(Guid supplierId)
    {
        var supplier = _suppliers.FirstOrDefault(item => item.Id == supplierId);
        return new DocumentLineInput
        {
            AccountId = supplier?.DefaultExpenseAccountId ?? Guid.Empty,
            TaxCodeId = _taxCodes.FirstOrDefault(code => code.IsActive && code.Code == "VAT16")?.Id ?? Guid.Empty
        };
    }

    private void SupplierChosen(Guid supplierId)
    {
        _documentSupplierId = supplierId;

        if (_documentLines.Count == 1 && _documentLines[0].NetAmount == 0m)
        {
            _documentLines = [NewLine(supplierId)];
        }
    }

    /// <summary>An estimate from each code's current rate; the server prices the lines from the rate in force on the document date.</summary>
    private decimal EstimatedTax(DocumentLineInput line)
    {
        var rate = _taxCodes.FirstOrDefault(code => code.Id == line.TaxCodeId)?.CurrentRate ?? 0m;
        return decimal.Round(line.NetAmount * rate / 100m, 2, MidpointRounding.AwayFromZero);
    }

    private bool DocumentReady => _documentSupplierId != Guid.Empty && !string.IsNullOrWhiteSpace(_documentReference)
        && !string.IsNullOrWhiteSpace(_documentNarration) && _documentLines.Count > 0
        && _documentLines.All(line => line.AccountId != Guid.Empty && line.TaxCodeId != Guid.Empty && line.NetAmount > 0m
            && !string.IsNullOrWhiteSpace(line.Description));

    private async Task SaveDocumentAsync()
    {
        var lines = _documentLines.Select(line => new SupplierDocumentLineRequest(line.AccountId, line.BranchId, line.Description.Trim(), line.NetAmount,
            line.TaxCodeId)).ToArray();

        var date = DateOnly.FromDateTime(_documentDate ?? Today);

        if (_creditFor is { } original)
        {
            await WriteAsync(() => Api.PostAsync("supplier-credit-notes", new CreateSupplierCreditNoteRequest(original.Id, _documentReference.Trim(),
                Text(_documentEtims), date, _documentNarration.Trim(), lines), _lifetime.Token),
                "The credit note is prepared. Someone else posts it.", async _ =>
                {
                    _enteringDocument = false;
                    await LoadPayablesAsync();
                });

            return;
        }

        var due = _documentDue is { } chosen ? DateOnly.FromDateTime(chosen) : (DateOnly?)null;
        await WriteAsync(() => Api.PostAsync("supplier-invoices", new CreateSupplierInvoiceRequest(_bookId, _documentSupplierId,
            _documentReference.Trim(), Text(_documentEtims), date, due, _documentNarration.Trim(), lines), _lifetime.Token),
            "The supplier invoice is prepared. Someone else posts it.", async _ =>
            {
                _enteringDocument = false;
                await LoadPayablesAsync();
            });
    }

    private void AskPostDocument(SupplierDocumentResponse document)
    {
        var kind = document.Kind == "CreditNote" ? "Credit Note" : "Invoice";
        _action = new PendingAction(document.Id, $"Post Supplier {kind} {document.SupplierReference}", "Post", PendingKind.PostSupplierDocument,
            $"{document.Supplier} · {document.DocumentDate:yyyy-MM-dd} · {Money(document.Total)}. Once posted, only a credit note or a new document can correct it.");
    }

    private async Task DiscardDocumentAsync(SupplierDocumentResponse document)
    {
        await WriteAsync(() => Api.PostAsync($"supplier-documents/{document.Id:D}/discard", null, _lifetime.Token),
            "The draft is discarded and kept for the audit trail.", async _ => await LoadPayablesAsync());
    }

    private void StartPayment()
    {
        _preparingPayment = true;
        _paymentSupplierId = Guid.Empty;
        _paymentAccountId = Guid.Empty;
        _paymentBranchId = null;
        _paymentDate = Today;
        _paymentReference = "";
        _paymentAmount = 0m;
        _paymentAllocations = [];
    }

    private async Task PaymentSupplierChosen(Guid supplierId)
    {
        _paymentSupplierId = supplierId;
        _paymentAllocations = [];
        await RunAsync(async () =>
        {
            if (await OpenInvoicesAsync(supplierId) is { } invoices)
            {
                _paymentAllocations = invoices.Select(invoice => new AllocationInput(invoice)).ToList();
            }
        });
    }

    /// <summary>The supplier's open invoices, oldest due first. Read from the server because the list on screen may be filtered; null when refused.</summary>
    private async Task<SupplierDocumentResponse[]?> OpenInvoicesAsync(Guid supplierId)
    {
        var invoices = await Api.GetAsync<IReadOnlyList<SupplierDocumentResponse>>(
            $"books/{_bookId:D}/supplier-documents?supplierId={supplierId:D}&kind=Invoice&status=Posted", _lifetime.Token);

        return Accept(invoices) ? (invoices.Data ?? []).Where(item => item.Open > 0m).OrderBy(item => item.DueDate).ToArray() : null;
    }

    private decimal PlannedAllocation => _paymentAllocations.Sum(line => line.Amount);

    private bool PaymentReady => _paymentSupplierId != Guid.Empty && _paymentAccountId != Guid.Empty && _paymentAmount > 0m
        && !string.IsNullOrWhiteSpace(_paymentReference) && PlannedAllocation <= _paymentAmount
        && _paymentAllocations.All(line => line.Amount >= 0m && line.Amount <= line.Invoice.Open);

    /// <summary>Fills the allocations oldest due first, up to the payment amount.</summary>
    private void AllocateOldestFirst()
    {
        var left = _paymentAmount;

        foreach (var line in _paymentAllocations)
        {
            line.Amount = Math.Min(left, line.Invoice.Open);
            left -= line.Amount;
        }
    }

    private async Task SavePaymentAsync()
    {
        var request = new CreateSupplierPaymentRequest(_bookId, _paymentSupplierId, _paymentAccountId, _paymentBranchId,
            DateOnly.FromDateTime(_paymentDate ?? Today), _paymentReference.Trim(), _paymentAmount,
            _paymentAllocations.Where(line => line.Amount > 0m).Select(line => new AllocationLineRequest(line.Invoice.Id, line.Amount)).ToArray());

        await WriteAsync(() => Api.PostAsync("supplier-payments", request, _lifetime.Token), "The payment is prepared. Someone else posts it.", async _ =>
        {
            _preparingPayment = false;
            await LoadPayablesAsync();
        });
    }

    private void AskPostPayment(SupplierPaymentResponse payment)
    {
        _action = new PendingAction(payment.Id, $"Post Supplier Payment {payment.Reference}", "Post", PendingKind.PostSupplierPayment,
            $"{payment.Supplier} · {payment.PaymentDate:yyyy-MM-dd} · {Money(payment.Amount)} from {payment.PaymentAccount}. Once posted, it cannot be changed.");
    }

    private async Task DiscardPaymentAsync(SupplierPaymentResponse payment)
    {
        await WriteAsync(() => Api.PostAsync($"supplier-payments/{payment.Id:D}/discard", null, _lifetime.Token),
            "The draft payment is discarded and kept for the audit trail.", async _ => await LoadPayablesAsync());
    }

    private async Task StartAllocation(Guid sourceId, Guid supplierId, string label, decimal available)
    {
        await RunAsync(async () =>
        {
            if (await OpenInvoicesAsync(supplierId) is not { } invoices)
            {
                return;
            }

            _allocateInvoices = invoices;
            _allocateInvoiceId = invoices.FirstOrDefault()?.Id ?? Guid.Empty;
            _allocateAmount = Math.Min(available, invoices.FirstOrDefault()?.Open ?? 0m);
            _allocateAvailable = available;
            _allocateSourceLabel = label;
            _allocateDate = Today;
            _allocateSourceId = sourceId;
        });
    }

    private async Task SaveAllocationAsync()
    {
        var request = new AllocateSupplierCreditRequest(_allocateSourceId!.Value, _allocateInvoiceId, _allocateAmount,
            DateOnly.FromDateTime(_allocateDate ?? Today));

        await WriteAsync(() => Api.PostAsync("supplier-allocations", request, _lifetime.Token), "The credit is set against the invoice.", async _ =>
        {
            _allocateSourceId = null;
            await LoadPayablesAsync();
        });
    }

    private async Task LoadPayablesReportsAsync()
    {
        var asAt = DateOnly.FromDateTime(_payablesAsAt ?? Today);
        await RunAsync(async () =>
        {
            var aged = await Api.GetAsync<AgedPayablesResponse>($"books/{_bookId:D}/aged-payables?asAt={asAt:yyyy-MM-dd}", _lifetime.Token);
            var reconciliation = await Api.GetAsync<PayablesReconciliationResponse>(
                $"books/{_bookId:D}/payables-reconciliation?asAt={asAt:yyyy-MM-dd}", _lifetime.Token);

            if (Accept(aged) && Accept(reconciliation))
            {
                _agedPayables = aged.Data;
                _payablesReconciliation = reconciliation.Data;
            }
        });
    }

    private async Task LoadStatementAsync()
    {
        if (_statementSupplierId == Guid.Empty || !Range(out var from, out var to))
        {
            return;
        }

        await RunAsync(async () =>
        {
            var statement = await Api.GetAsync<SupplierStatementResponse>(
                $"suppliers/{_statementSupplierId:D}/statement?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", _lifetime.Token);

            if (Accept(statement))
            {
                _statement = statement.Data;
            }
        });
    }

    private async Task OpenStatementAsync(SupplierResponse supplier)
    {
        _statementSupplierId = supplier.Id;
        _tab = 3;
        await LoadStatementAsync();
    }

    /// <summary>Runs a confirmed payables post; returns false when the pending action is not a payables one.</summary>
    private async Task<bool> ConfirmPayablesAsync(PendingAction action)
    {
        var (route, success) = action.Kind switch
        {
            PendingKind.PostSupplierDocument => ($"supplier-documents/{action.Id:D}/post", "The supplier document is posted."),
            PendingKind.PostSupplierPayment => ($"supplier-payments/{action.Id:D}/post", "The supplier payment is posted."),
            _ => ("", "")
        };

        if (route.Length == 0)
        {
            return false;
        }

        await WriteAsync(() => Api.PostAsync(route, null, _lifetime.Token), success, async _ =>
        {
            _action = null;
            // Posting also writes a journal, so the ledger, VAT and report views reload too.
            await LoadBookAsync();
        });

        return true;
    }

    private static Color PayablesStatusColor(string status)
    {
        return status switch
        {
            "Posted" => Color.Success,
            "Draft" => Color.Warning,
            _ => Color.Default
        };
    }

    private sealed class DocumentLineInput
    {
        public Guid AccountId
        {
            get; set;
        }
        public Guid? BranchId
        {
            get; set;
        }
        public string Description { get; set; } = "";
        public decimal NetAmount
        {
            get; set;
        }
        public Guid TaxCodeId
        {
            get; set;
        }
    }

    private sealed class AllocationInput(SupplierDocumentResponse invoice)
    {
        public SupplierDocumentResponse Invoice { get; } = invoice;
        public decimal Amount
        {
            get; set;
        }
    }
}
