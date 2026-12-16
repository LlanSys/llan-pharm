using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Components;

/// <summary>
/// Receivables: customer and scheme accounts, the invoices and credit notes sales issue, receipts, deposits and refunds, reports, and
/// the queue of sales and settlements on their way into the ledger. One person prepares a receipt and another posts it.
/// </summary>
public partial class Receivables : IDisposable
{
    private const string CreditKind = "Credit";
    private const string SchemeKind = "Scheme";
    private const string InvoiceKind = "Invoice";
    private const string ReceiptKind = "Receipt";
    private const string DepositKind = "Deposit";
    private const string RefundKind = "Refund";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Inject]
    private IAccountingLedgerClient Api { get; set; } = default!;

    [Inject]
    private IAuthSession AuthSession { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public Guid BookId
    {
        get; set;
    }

    [Parameter, EditorRequired]
    public IReadOnlyList<AccountResponse> Accounts { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<BranchOptionResponse> Branches { get; set; } = [];

    /// <summary>Raised after a journal is posted, so the rest of the page can reload.</summary>
    [Parameter]
    public EventCallback OnChanged
    {
        get; set;
    }

    private readonly CancellationTokenSource _lifetime = new();
    private Guid _loadedBookId;
    private bool _busy;
    private string? _message;
    private int _tab;

    private IReadOnlyList<CustomerResponse> _customers = [];
    private IReadOnlyList<CashAccountResponse> _cash = [];
    private IReadOnlyList<CustomerDocumentResponse> _documents = [];
    private Guid? _documentCustomerId;
    private bool _openOnly = true;
    private IReadOnlyList<CustomerReceiptResponse> _receipts = [];
    private string? _receiptStatus;
    private CustomerReceiptResponse? _posting;

    private bool _editingCustomer;
    private Guid? _customerId;
    private string _customerKind = CreditKind;
    private string _customerCode = "";
    private string _customerName = "";
    private string _customerPin = "";
    private int _customerTerms = 30;
    private decimal? _customerLimit;
    private bool _customerActive = true;

    private bool _preparing;
    private CustomerReceiptResponse? _refundOf;
    private string _receiptKind = ReceiptKind;
    private Guid _receiptCustomerId;
    private string _moneyKey = "";
    private Guid? _moneyBranchId;
    private DateTime? _receiptDate;
    private string _receiptReference = "";
    private decimal _receiptAmount;
    private IReadOnlyList<OpenInvoice> _openInvoices = [];

    private UnusedMoney? _allocating;
    private Guid _allocateInvoiceId;
    private DateTime? _allocateDate;
    private decimal _allocateAmount;

    private DateTime? _asAt;
    private AgedReceivablesResponse? _aged;
    private ReceivablesReconciliationResponse? _reconciliation;
    private Guid? _statementCustomerId;
    private DateTime? _statementFrom;
    private DateTime? _statementTo;
    private CustomerStatementResponse? _statement;

    private string _queueStatus = SourcePostingStatuses.Open;
    private int _queuePage;
    private bool _queueHasMore;
    private IReadOnlyList<SourcePostingResponse> _queue = [];

    private DateTime Today => Clock.GetLocalNow().Date;

    private bool CanPrepare => AuthSession.HasPermission("accounting.prepare_receivables");

    private bool CanPost => AuthSession.HasPermission("accounting.post_receivables");

    private bool CanRetry => AuthSession.HasPermission("accounting.post_journals");

    /// <summary>The active registered cash accounts, or every asset account that takes postings until the book registers one.</summary>
    private IEnumerable<MoneyOption> MoneyOptions => _cash.Count > 0
        ? _cash.Where(item => item.IsActive).Select(item => new MoneyOption(item.Id.ToString("D"),
            item.Name + (item.BranchId is null ? "" : $" ({BranchName(item.BranchId)})"), item.AccountId, item.BranchId, false))
        : Accounts.Where(account => account.Type == "Asset" && !account.IsHeader && !account.IsControl && account.IsActive)
            .Select(account => new MoneyOption(account.Id.ToString("D"), $"{account.Code} {account.Name}", account.Id, null, account.RequiresBranch));

    private MoneyOption? ChosenMoney => MoneyOptions.FirstOrDefault(item => string.Equals(item.Key, _moneyKey, StringComparison.Ordinal));

    private bool MoneyNeedsBranch => ChosenMoney?.NeedsBranch == true;

    private bool CustomerReady => !string.IsNullOrWhiteSpace(_customerCode) && !string.IsNullOrWhiteSpace(_customerName) && _customerTerms is >= 0 and <= 365;

    private bool ReceiptReady => ChosenMoney is not null && (!MoneyNeedsBranch || _moneyBranchId is not null) && _receiptDate is not null && _receiptAmount > 0m
        && !string.IsNullOrWhiteSpace(_receiptReference) && (_refundOf is not null ? _receiptAmount <= _refundOf.Unused
            : _receiptCustomerId != Guid.Empty && (_receiptKind != ReceiptKind || _openInvoices.Sum(line => line.Amount) <= _receiptAmount));

    private bool AllocationReady => _allocateInvoiceId != Guid.Empty && _allocateDate is not null && _allocateAmount > 0m && _allocateAmount <= _allocating?.Unused;

    private bool StatementReady => _statementCustomerId is not null && _statementFrom is not null && _statementTo is not null && _statementFrom <= _statementTo;

    protected override async Task OnParametersSetAsync()
    {
        if (BookId == _loadedBookId)
        {
            return;
        }

        _loadedBookId = BookId;
        _posting = null;
        _editingCustomer = false;
        _preparing = false;
        _allocating = null;
        _documentCustomerId = null;
        _statementCustomerId = null;
        _statement = null;
        _aged = null;
        _reconciliation = null;
        _queuePage = 0;
        _asAt = Today;
        _statementFrom = new DateTime(Today.Year, 1, 1);
        _statementTo = Today;
        await RunAsync(LoadAsync);
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task LoadAsync()
    {
        var customers = await Api.GetAsync<IReadOnlyList<CustomerResponse>>($"books/{BookId:D}/customers", _lifetime.Token);
        var cash = await Api.GetAsync<IReadOnlyList<CashAccountResponse>>($"books/{BookId:D}/cash-accounts", _lifetime.Token);

        if (!Accept(customers) || !Accept(cash))
        {
            return;
        }

        _customers = customers.Data ?? [];
        _cash = cash.Data ?? [];
        await LoadDocumentsAsync();
        await LoadReceiptsAsync();
        await LoadQueueAsync();
    }

    private async Task LoadDocumentsAsync()
    {
        var customer = _documentCustomerId is { } id ? $"&customerId={id:D}" : "";
        var documents = await Api.GetAsync<IReadOnlyList<CustomerDocumentResponse>>(
            $"books/{BookId:D}/customer-documents?openOnly={(_openOnly ? "true" : "false")}{customer}", _lifetime.Token);

        if (Accept(documents))
        {
            _documents = documents.Data ?? [];
        }
    }

    private async Task LoadReceiptsAsync()
    {
        var status = _receiptStatus is null ? "" : $"?status={_receiptStatus}";
        var receipts = await Api.GetAsync<IReadOnlyList<CustomerReceiptResponse>>($"books/{BookId:D}/customer-receipts{status}", _lifetime.Token);

        if (Accept(receipts))
        {
            _receipts = receipts.Data ?? [];
        }
    }

    private async Task LoadQueueAsync()
    {
        var queue = await Api.GetAsync<LedgerPage<SourcePostingResponse>>(
            $"books/{BookId:D}/source-postings?status={_queueStatus}&page={_queuePage}", _lifetime.Token);

        if (Accept(queue))
        {
            _queue = queue.Data?.Items ?? [];
            _queueHasMore = queue.Data?.HasMore ?? false;
        }
    }

    private async Task FilterDocumentsByCustomerAsync(Guid? id)
    {
        _documentCustomerId = id;
        await RunAsync(LoadDocumentsAsync);
    }

    private async Task FilterOpenAsync(bool openOnly)
    {
        _openOnly = openOnly;
        await RunAsync(LoadDocumentsAsync);
    }

    private async Task FilterReceiptsAsync(string? status)
    {
        _receiptStatus = status;
        await RunAsync(LoadReceiptsAsync);
    }

    private async Task FilterQueueAsync(string status)
    {
        _queueStatus = status;
        _queuePage = 0;
        await RunAsync(LoadQueueAsync);
    }

    private async Task TurnQueueAsync(int step)
    {
        _queuePage += step;
        await RunAsync(LoadQueueAsync);
    }

    private void StartCustomer(CustomerResponse? customer)
    {
        _editingCustomer = true;
        _customerId = customer?.Id;
        _customerKind = customer?.Kind ?? CreditKind;
        _customerCode = customer?.Code ?? "";
        _customerName = customer?.Name ?? "";
        _customerPin = customer?.KraPin ?? "";
        _customerTerms = customer?.PaymentTermsDays ?? 30;
        _customerLimit = customer?.CreditLimit;
        _customerActive = customer?.IsActive ?? true;
    }

    private async Task SaveCustomerAsync()
    {
        var name = _customerName.Trim();
        var pin = string.IsNullOrWhiteSpace(_customerPin) ? null : _customerPin.Trim();
        await WriteAsync(() => _customerId is { } id
                ? Api.PutAsync($"customers/{id:D}", new UpdateCustomerRequest(name, pin, _customerTerms, _customerLimit, _customerActive), _lifetime.Token)
                : Api.PostAsync("customers", new CreateCustomerRequest(BookId, _customerCode.Trim(), _customerKind, name, pin, _customerTerms, _customerLimit, null),
                    _lifetime.Token),
            $"{name} is saved.", () => _editingCustomer = false);
    }

    /// <summary>Opens the receipt form: empty, or as a refund of what is unused on a receipt or deposit.</summary>
    private void StartReceipt(CustomerReceiptResponse? refundOf)
    {
        _preparing = true;
        _allocating = null;
        _refundOf = refundOf;
        _receiptKind = refundOf is null ? ReceiptKind : RefundKind;
        _receiptCustomerId = refundOf?.CustomerId ?? Guid.Empty;
        _receiptDate = Today;
        _receiptReference = "";
        _receiptAmount = refundOf?.Unused ?? 0m;
        _openInvoices = [];
        var options = MoneyOptions.ToArray();
        MoneyChosen(options.Length == 1 ? options[0].Key : "");
    }

    private void MoneyChosen(string key)
    {
        _moneyKey = key;
        _moneyBranchId = MoneyNeedsBranch && Branches.Count == 1 ? Branches[0].Id : null;
    }

    private async Task ReceiptCustomerChosenAsync(Guid id)
    {
        _receiptCustomerId = id;
        await RunAsync(() => LoadOpenInvoicesAsync(id));
    }

    private async Task LoadOpenInvoicesAsync(Guid customerId)
    {
        _openInvoices = [];
        var documents = await Api.GetAsync<IReadOnlyList<CustomerDocumentResponse>>(
            $"books/{BookId:D}/customer-documents?customerId={customerId:D}&kind={InvoiceKind}&openOnly=true", _lifetime.Token);

        if (Accept(documents))
        {
            _openInvoices = [.. (documents.Data ?? []).OrderBy(item => item.DueDate).ThenBy(item => item.DocumentDate)
                .Select(item => new OpenInvoice(item.Id, item.Reference, item.DueDate, item.Open))];
        }
    }

    private void AllocateOldestFirst()
    {
        var left = _receiptAmount;

        foreach (var line in _openInvoices)
        {
            line.Amount = Math.Min(left, line.Open);
            left -= line.Amount;
        }
    }

    private async Task SaveReceiptAsync()
    {
        var money = ChosenMoney!;
        var allocations = _receiptKind == ReceiptKind
            ? _openInvoices.Where(line => line.Amount > 0m).Select(line => new ReceiptAllocationRequest(line.Id, line.Amount)).ToArray()
            : [];

        var request = new CreateCustomerReceiptRequest(BookId, _receiptCustomerId, _receiptKind, money.AccountId, money.BranchId ?? _moneyBranchId,
            DateOnly.FromDateTime(_receiptDate ?? Today), _receiptReference.Trim(), _receiptAmount, allocations, _refundOf?.Id);

        await WriteAsync(() => Api.PostAsync("customer-receipts", request, _lifetime.Token), "The draft is prepared. Someone else posts it.",
            () => _preparing = false);
    }

    private async Task PostReceiptAsync()
    {
        var row = _posting!;
        await WriteAsync(() => Api.PostAsync($"customer-receipts/{row.Id:D}/post", null, _lifetime.Token), $"{row.Kind} {row.Reference} is posted.",
            () => _posting = null, true);
    }

    private Task DiscardAsync(CustomerReceiptResponse row)
    {
        return WriteAsync(() => Api.PostAsync($"customer-receipts/{row.Id:D}/discard", null, _lifetime.Token),
            "The draft is discarded and kept for the audit trail.", () => { });
    }

    private async Task StartAllocationAsync(UnusedMoney source)
    {
        _preparing = false;
        _allocating = source;
        _allocateInvoiceId = Guid.Empty;
        _allocateDate = Today;
        _allocateAmount = 0m;
        await RunAsync(async () =>
        {
            await LoadOpenInvoicesAsync(source.CustomerId);

            if (_openInvoices.Count > 0)
            {
                AllocateInvoiceChosen(_openInvoices[0].Id);
            }
        });
    }

    private void AllocateInvoiceChosen(Guid id)
    {
        _allocateInvoiceId = id;
        _allocateAmount = Math.Min(_allocating?.Unused ?? 0m, _openInvoices.FirstOrDefault(line => line.Id == id)?.Open ?? 0m);
    }

    private async Task SaveAllocationAsync()
    {
        var source = _allocating!;
        var request = new AllocateCustomerCreditRequest(source.Id, _allocateInvoiceId, _allocateAmount, DateOnly.FromDateTime(_allocateDate ?? Today));
        await WriteAsync(() => Api.PostAsync("customer-allocations", request, _lifetime.Token), $"{Money(_allocateAmount)} of {source.Label} is allocated.",
            () => _allocating = null, source.IsDeposit);
    }

    private async Task LoadReportsAsync()
    {
        await RunAsync(async () =>
        {
            var asAt = Iso(_asAt ?? Today);
            var aged = await Api.GetAsync<AgedReceivablesResponse>($"books/{BookId:D}/aged-receivables?asAt={asAt}", _lifetime.Token);
            var reconciliation = await Api.GetAsync<ReceivablesReconciliationResponse>($"books/{BookId:D}/receivables-reconciliation?asAt={asAt}", _lifetime.Token);

            if (Accept(aged) && Accept(reconciliation))
            {
                _aged = aged.Data;
                _reconciliation = reconciliation.Data;
            }
        });
    }

    private async Task OpenStatementAsync(Guid customerId)
    {
        _statementCustomerId = customerId;
        _tab = 3;
        await LoadStatementAsync();
    }

    private async Task LoadStatementAsync()
    {
        await RunAsync(async () =>
        {
            var statement = await Api.GetAsync<CustomerStatementResponse>(
                $"customers/{_statementCustomerId:D}/statement?from={Iso(_statementFrom ?? Today)}&to={Iso(_statementTo ?? Today)}", _lifetime.Token);

            if (Accept(statement))
            {
                _statement = statement.Data;
            }
        });
    }

    private async Task RetryAsync()
    {
        await RunAsync(async () =>
        {
            var run = await Api.PostForAsync<SourcePostingRunResponse>("source-postings/process", null, _lifetime.Token);

            if (!Accept(run))
            {
                return;
            }

            _message = run.Data is { Posted: 0, Failed: 0 } ? "Nothing was waiting." : $"{run.Data!.Posted} posted, {run.Data.Failed} still refused.";
            await LoadAsync();

            if (run.Data.Posted > 0)
            {
                await OnChanged.InvokeAsync();
            }
        });
    }

    private async Task RunAsync(Func<Task> work)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;

        try
        {
            await work();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page closed.
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task WriteAsync(Func<Task<AppResponse<Guid>>> write, string success, Action after, bool changesLedger = false)
    {
        await RunAsync(async () =>
        {
            if (!Accept(await write()))
            {
                return;
            }

            after();
            _message = success;
            await LoadAsync();

            if (changesLedger)
            {
                await OnChanged.InvokeAsync();
            }
        });
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _message = UserMessageSanitizer.Normalize(response.Message, "The receivables request could not be completed.");
        return false;
    }

    private bool Mine(string actor)
    {
        return string.Equals(actor, AuthSession.CurrentUser?.AppUserId, StringComparison.Ordinal);
    }

    private string Person(string actor, string? name)
    {
        return Mine(actor) ? "you" : name ?? "Unknown user";
    }

    private string PreparedAndPosted(CustomerReceiptResponse row)
    {
        var prepared = "Prepared by " + Person(row.CreatedBy, row.CreatedByName);
        return row.PostedBy is null ? prepared : $"{prepared}; posted by {Person(row.PostedBy, row.PostedByName)}";
    }

    private string BranchName(Guid? id)
    {
        return id is null ? "" : Branches.FirstOrDefault(branch => branch.Id == id)?.Name ?? "Other branch";
    }

    private static string KindName(string kind)
    {
        return kind == SchemeKind ? "Scheme" : "Credit customer";
    }

    private static string DocumentName(string kind)
    {
        return kind switch
        {
            "CreditNote" => "Credit note",
            "DepositUsed" => "Deposit used",
            _ => kind
        };
    }

    private static string QueueName(string kind)
    {
        return kind switch
        {
            "SaleReturn" => "Return",
            "ProviderSettlement" => "Provider settlement",
            _ => kind
        };
    }

    private static string Money(decimal value)
    {
        return value < 0m ? $"({(-value).ToString("N2", Culture)})" : value.ToString("N2", Culture);
    }

    private static string Day(DateOnly value)
    {
        return value.ToString("yyyy-MM-dd", Culture);
    }

    private static string Iso(DateTime value)
    {
        return value.ToString("yyyy-MM-dd", Culture);
    }

    private static Color StatusColor(string status)
    {
        return status switch
        {
            "Posted" => Color.Success,
            "Draft" or "Pending" => Color.Warning,
            "Failed" => Color.Error,
            _ => Color.Default
        };
    }

    private sealed record MoneyOption(string Key, string Label, Guid AccountId, Guid? BranchId, bool NeedsBranch);

    private sealed record UnusedMoney(Guid Id, Guid CustomerId, string Label, decimal Unused, bool IsDeposit);

    private sealed class OpenInvoice(Guid id, string reference, DateOnly dueDate, decimal open)
    {
        public Guid Id { get; } = id;
        public string Reference { get; } = reference;
        public DateOnly DueDate { get; } = dueDate;
        public decimal Open { get; } = open;
        public decimal Amount
        {
            get; set;
        }
    }
}
