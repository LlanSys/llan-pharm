using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Components;

/// <summary>
/// Cash and bank: registered accounts, receipts, payments and transfers, statement import, matching and the bank reconciliation.
/// One person prepares a transaction and another posts it; posting is confirmed first.
/// </summary>
public partial class CashAndBank : IDisposable
{
    private const long MaxFileBytes = 2 * 1024 * 1024;
    private const int ShownLines = 200;
    private const string Receipt = "Receipt";
    private const string Payment = "Payment";
    private const string Transfer = "Transfer";
    private const string CashKind = "Cash";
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

    /// <summary>Raised after a journal is posted or an account is registered, so the rest of the page can reload.</summary>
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
    private Confirmation? _confirm;

    private IReadOnlyList<CashAccountResponse> _cash = [];
    private IReadOnlyList<CashTransactionResponse> _transactions = [];
    private string? _transactionStatus;

    private bool _editingAccount;
    private Guid? _accountId;
    private Guid _ledgerAccountId;
    private Guid? _accountBranchId;
    private string _accountKind = "Bank";
    private string _accountName = "";
    private string _accountNumber = "";
    private bool _accountActive = true;
    private bool _hasLayout;
    private LayoutInput _layout = LayoutInput.Bank();

    private bool _preparing;
    private StatementLineResponse? _explains;
    private string _kind = Payment;
    private Guid _fromId;
    private Guid _toId;
    private Guid _counterId;
    private Guid? _counterBranchId;
    private DateTime? _date;
    private string _reference = "";
    private string _narration = "";
    private decimal _amount;

    private Guid _selectedId;
    private IReadOnlyList<BankStatementResponse> _statements = [];
    private IBrowserFile? _file;
    private int _fileInput;
    private DateTime? _statementFrom;
    private DateTime? _statementTo;
    private decimal _opening;
    private decimal _closing;

    private CashMatchingResponse? _matching;
    private readonly HashSet<Guid> _chosenStatement = [];
    private readonly HashSet<Guid> _chosenLedger = [];

    private DateTime? _asAt;
    private CashReconciliationResponse? _report;

    private DateTime Today => Clock.GetLocalNow().Date;

    private bool CanPrepare => AuthSession.HasPermission("accounting.prepare_cash");

    private bool CanPost => AuthSession.HasPermission("accounting.post_cash");

    private bool CanConfigure => AuthSession.HasPermission("accounting.configure");

    private IEnumerable<CashAccountResponse> ActiveCash => _cash.Where(item => item.IsActive);

    private IEnumerable<CashAccountResponse> StatementAccounts => _cash.Where(item => item.Kind != CashKind);

    private CashAccountResponse? Selected => _cash.FirstOrDefault(item => item.Id == _selectedId);

    /// <summary>Asset accounts that can be registered. An account that needs a branch can be registered once per branch.</summary>
    private IEnumerable<AccountResponse> Registrable => Accounts.Where(account => account.Type == "Asset" && !account.IsHeader && !account.IsControl
        && account.IsActive && (account.RequiresBranch || _cash.All(item => item.AccountId != account.Id)));

    private bool LedgerAccountNeedsBranch => Accounts.FirstOrDefault(account => account.Id == _ledgerAccountId)?.RequiresBranch == true;

    private IEnumerable<AccountResponse> CounterAccounts => Accounts.Where(account => !account.IsHeader && !account.IsControl && account.IsActive
        && _cash.All(item => item.AccountId != account.Id));

    protected override async Task OnParametersSetAsync()
    {
        if (BookId == _loadedBookId)
        {
            return;
        }

        _loadedBookId = BookId;
        _confirm = null;
        _editingAccount = false;
        _preparing = false;
        _selectedId = Guid.Empty;
        _statements = [];
        _matching = null;
        _report = null;
        _asAt = Today;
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
        var cash = await Api.GetAsync<IReadOnlyList<CashAccountResponse>>($"books/{BookId:D}/cash-accounts", _lifetime.Token);

        if (!Accept(cash))
        {
            return;
        }

        _cash = cash.Data ?? [];

        if (StatementAccounts.All(item => item.Id != _selectedId))
        {
            _selectedId = StatementAccounts.FirstOrDefault()?.Id ?? Guid.Empty;
        }

        await LoadTransactionsAsync();

        if (_selectedId != Guid.Empty)
        {
            await LoadSelectedAsync();
        }
    }

    private async Task LoadTransactionsAsync()
    {
        var status = _transactionStatus is null ? "" : $"?status={_transactionStatus}";
        var transactions = await Api.GetAsync<IReadOnlyList<CashTransactionResponse>>($"books/{BookId:D}/cash-transactions{status}", _lifetime.Token);

        if (Accept(transactions))
        {
            _transactions = transactions.Data ?? [];
        }
    }

    private async Task LoadSelectedAsync()
    {
        var statements = await Api.GetAsync<IReadOnlyList<BankStatementResponse>>($"cash-accounts/{_selectedId:D}/statements", _lifetime.Token);
        var matching = await Api.GetAsync<CashMatchingResponse>($"cash-accounts/{_selectedId:D}/matching", _lifetime.Token);

        if (!Accept(statements) || !Accept(matching))
        {
            return;
        }

        _statements = statements.Data ?? [];
        _matching = matching.Data;
        _chosenStatement.Clear();
        _chosenLedger.Clear();
        _report = null;

        // The next statement normally starts the day after the last one, at its closing balance.
        var last = _statements.Where(item => !item.IsVoided).MaxBy(item => item.ToDate);
        _statementFrom = last?.ToDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
        _statementTo = null;
        _opening = last?.ClosingBalance ?? 0m;
        _closing = 0m;
    }

    private async Task SelectAsync(Guid id)
    {
        _selectedId = id;
        _matching = null;
        _explains = null;
        _preparing = false;
        await RunAsync(LoadSelectedAsync);
    }

    private async Task FilterTransactionsAsync(string? status)
    {
        _transactionStatus = status;
        await RunAsync(LoadTransactionsAsync);
    }

    private void StartAccount(CashAccountResponse? account)
    {
        _editingAccount = true;
        _accountId = account?.Id;
        _ledgerAccountId = account?.AccountId ?? Guid.Empty;
        _accountBranchId = account?.BranchId;
        _accountKind = account?.Kind ?? "Bank";
        _accountName = account?.Name ?? "";
        _accountNumber = account?.AccountNumber ?? "";
        _accountActive = account?.IsActive ?? true;
        _hasLayout = account?.Layout is not null;
        _layout = account?.Layout is { } layout ? LayoutInput.From(layout) : _accountKind == "Mpesa" ? LayoutInput.Mpesa() : LayoutInput.Bank();
    }

    private void LedgerAccountChosen(Guid id)
    {
        _ledgerAccountId = id;
        _accountBranchId = null;

        if (_accountName.Length == 0)
        {
            _accountName = Accounts.FirstOrDefault(account => account.Id == id)?.Name ?? "";
        }
    }

    private void KindChosen(string kind)
    {
        _accountKind = kind;
        _hasLayout &= kind != CashKind;
        _layout = kind == "Mpesa" ? LayoutInput.Mpesa() : LayoutInput.Bank();
    }

    private bool AccountReady => _ledgerAccountId != Guid.Empty && !string.IsNullOrWhiteSpace(_accountName)
        && (_accountId is not null || !LedgerAccountNeedsBranch || _accountBranchId is not null);

    private async Task SaveAccountAsync()
    {
        var layout = _hasLayout && _accountKind != CashKind ? _layout.ToDto() : null;
        var number = string.IsNullOrWhiteSpace(_accountNumber) ? null : _accountNumber.Trim();
        var name = _accountName.Trim();
        await WriteAsync(() => _accountId is { } id
                ? Api.PutAsync($"cash-accounts/{id:D}", new UpdateCashAccountRequest(name, number, layout, _accountActive), _lifetime.Token)
                : Api.PostAsync("cash-accounts", new CreateCashAccountRequest(BookId, _ledgerAccountId, _accountBranchId, _accountKind, name, number, layout),
                    _lifetime.Token),
            $"{name} is saved.", () => _editingAccount = false, true);
    }

    private void StartTransaction()
    {
        _preparing = true;
        _explains = null;
        _kind = Payment;
        _fromId = ActiveCash.FirstOrDefault()?.Id ?? Guid.Empty;
        _toId = Guid.Empty;
        _counterId = Guid.Empty;
        _counterBranchId = null;
        _date = Today;
        _reference = "";
        _narration = "";
        _amount = 0m;
    }

    /// <summary>Prepares the transaction a statement line shows and the ledger does not have, such as a bank charge or interest.</summary>
    private void StartFromLine(StatementLineResponse line)
    {
        StartTransaction();
        _explains = line;
        _amount = Math.Abs(line.Amount);
        _date = line.Date.ToDateTime(TimeOnly.MinValue);
        _reference = Short(line.Reference ?? $"STMT {line.Date:yyyy-MM-dd}", 60);
        _narration = Short(line.Description, 300);
        ExplainAs(line.Amount > 0m ? Receipt : Payment);

        if (line.Amount < 0m)
        {
            CounterChosen(CounterAccounts.FirstOrDefault(account => account.Code == "6130")?.Id ?? Guid.Empty);
        }
    }

    /// <summary>Keeps the statement's account on the side its line shows: money in enters it and money out leaves it.</summary>
    private void ExplainAs(string kind)
    {
        _kind = kind;

        if (_explains is not { } line)
        {
            return;
        }

        var incoming = kind == Transfer && line.Amount > 0m;
        _fromId = incoming ? Guid.Empty : _selectedId;
        _toId = incoming ? _selectedId : Guid.Empty;
    }

    private bool CounterNeedsBranch => CounterAccounts.FirstOrDefault(account => account.Id == _counterId)?.RequiresBranch == true;

    private void CounterChosen(Guid id)
    {
        _counterId = id;

        if (CounterNeedsBranch && Branches.Count == 1)
        {
            _counterBranchId ??= Branches[0].Id;
        }
    }

    private bool TransactionReady => _fromId != Guid.Empty && _date is not null && _amount > 0m && !string.IsNullOrWhiteSpace(_reference)
        && !string.IsNullOrWhiteSpace(_narration) && (_kind == Transfer ? _toId != Guid.Empty && _toId != _fromId : _counterId != Guid.Empty && (!CounterNeedsBranch || _counterBranchId is not null));

    private async Task SaveTransactionAsync()
    {
        var transfer = _kind == Transfer;
        var request = new CreateCashTransactionRequest(BookId, _kind, _fromId, transfer ? _toId : null, transfer ? null : _counterId,
            transfer ? null : _counterBranchId, DateOnly.FromDateTime(_date ?? Today), _reference.Trim(), _narration.Trim(), _amount, _explains?.Id);

        await WriteAsync(() => Api.PostAsync("cash-transactions", request, _lifetime.Token), "The draft is prepared. Someone else posts it.",
            () =>
            {
                _preparing = false;
                _explains = null;
            });
    }

    private void AskPost(CashTransactionResponse row)
    {
        _confirm = new Confirmation($"cash-transactions/{row.Id:D}/post", $"Post {row.Kind} {row.Reference}",
            $"{row.TransactionDate:yyyy-MM-dd} · {Money(row.Amount)} · {Route(row)}. Once posted, it cannot be changed.", "Post", $"{row.Kind} {row.Reference} is posted.", true);
    }

    private void AskVoid(BankStatementResponse row)
    {
        _confirm = new Confirmation($"bank-statements/{row.Id:D}/void", "Void Statement Import",
            $"{row.FileName} · {row.FromDate:yyyy-MM-dd} to {row.ToDate:yyyy-MM-dd} · {row.LineCount} line(s). The import stays on record and its lines stop counting.",
            "Void Import", "The import is voided. The statement can be imported again.", false);
    }

    private async Task ConfirmAsync()
    {
        var confirm = _confirm!;
        await WriteAsync(() => Api.PostAsync(confirm.Route, null, _lifetime.Token), confirm.Success, () => _confirm = null, confirm.ChangesLedger);
    }

    private Task DiscardAsync(CashTransactionResponse row)
    {
        return WriteAsync(() => Api.PostAsync($"cash-transactions/{row.Id:D}/discard", null, _lifetime.Token),
            "The draft is discarded and kept for the audit trail.", () => { });
    }

    private void SelectFile(InputFileChangeEventArgs args)
    {
        _file = args.File.Size is > 0 and <= MaxFileBytes ? args.File : null;
        _message = _file is null ? "Choose a CSV file of at most 2 MB." : null;
    }

    private bool ImportReady => _file is not null && _statementFrom is not null && _statementTo is not null && _statementFrom <= _statementTo;

    private async Task ImportAsync()
    {
        await RunAsync(async () =>
        {
            using var stream = _file!.OpenReadStream(MaxFileBytes, _lifetime.Token);
            using var form = new MultipartFormDataContent();
            using var file = new StreamContent(stream);
            using var from = new StringContent(_statementFrom!.Value.ToString("yyyy-MM-dd", Culture));
            using var to = new StringContent(_statementTo!.Value.ToString("yyyy-MM-dd", Culture));
            using var opening = new StringContent(_opening.ToString(Culture));
            using var closing = new StringContent(_closing.ToString(Culture));
            form.Add(file, "File", _file.Name);
            form.Add(from, "FromDate");
            form.Add(to, "ToDate");
            form.Add(opening, "OpeningBalance");
            form.Add(closing, "ClosingBalance");
            var result = await Api.UploadAsync($"cash-accounts/{_selectedId:D}/statements", form, _lifetime.Token);

            if (!Accept(result))
            {
                return;
            }

            _file = null;
            _fileInput++;
            await LoadAsync();
            _message = "The statement is imported. Match its lines next.";
        });
    }

    private static void Toggle(HashSet<Guid> chosen, Guid id, bool selected)
    {
        if (selected)
        {
            chosen.Add(id);
        }
        else
        {
            chosen.Remove(id);
        }
    }

    private decimal ChosenStatementTotal => _matching?.StatementLines.Where(line => _chosenStatement.Contains(line.Id)).Sum(line => line.Amount) ?? 0m;

    private decimal ChosenLedgerTotal => _matching?.LedgerLines.Where(line => _chosenLedger.Contains(line.Id)).Sum(line => line.Amount) ?? 0m;

    private bool MatchReady => _chosenStatement.Count + _chosenLedger.Count >= 2 && ChosenStatementTotal == ChosenLedgerTotal;

    private Task MatchChosenAsync()
    {
        return SaveMatchesAsync([new BankMatchGroup([.. _chosenStatement], [.. _chosenLedger])]);
    }

    private Task AcceptSuggestionsAsync(IEnumerable<MatchSuggestionResponse> suggestions)
    {
        return SaveMatchesAsync(suggestions.Take(500).Select(item => new BankMatchGroup([item.StatementLineId], [item.LedgerLineId])).ToArray());
    }

    private Task SaveMatchesAsync(IReadOnlyList<BankMatchGroup> matches)
    {
        return WriteAsync(() => Api.PostAsync($"cash-accounts/{_selectedId:D}/matches", new CreateBankMatchesRequest(matches), _lifetime.Token),
            matches.Count == 1 ? "The lines are matched." : $"{matches.Count} matches are saved.", () => { });
    }

    private Task UndoAsync(BankMatchResponse match)
    {
        return WriteAsync(() => Api.PostAsync($"bank-matches/{match.Id:D}/undo", null, _lifetime.Token), "The match is undone. Its lines are open again.", () => { });
    }

    private async Task ReportAsync()
    {
        var asAt = DateOnly.FromDateTime(_asAt ?? Today);
        await RunAsync(async () =>
        {
            var report = await Api.GetAsync<CashReconciliationResponse>($"cash-accounts/{_selectedId:D}/reconciliation?asAt={asAt:yyyy-MM-dd}", _lifetime.Token);

            if (Accept(report))
            {
                _report = report.Data;
            }
        });
    }

    private async Task RunAsync(Func<Task> work)
    {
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

        _message = UserMessageSanitizer.Normalize(response.Message, "The cash and bank request could not be completed.");
        return false;
    }

    private bool Mine(string actor)
    {
        return actor == AuthSession.CurrentUser?.AppUserId;
    }

    private string Person(string actor, string? name)
    {
        return Mine(actor) ? "you" : name ?? "Unknown user";
    }

    private string PreparedAndPosted(CashTransactionResponse row)
    {
        var prepared = "Prepared by " + Person(row.CreatedBy, row.CreatedByName);
        return row.PostedBy is null ? prepared : $"{prepared}; posted by {Person(row.PostedBy, row.PostedByName)}";
    }

    private string BranchName(Guid? id)
    {
        return id is null ? "" : Branches.FirstOrDefault(branch => branch.Id == id)?.Name ?? "Other branch";
    }

    private string Route(CashTransactionResponse row)
    {
        var counter = row.CounterAccount + (row.CounterBranchId is null ? "" : $" ({BranchName(row.CounterBranchId)})");
        return row.Kind switch
        {
            Receipt => $"{counter} to {row.CashAccount}",
            Transfer => $"{row.CashAccount} to {row.ToCashAccount}",
            _ => $"{row.CashAccount} to {counter}"
        };
    }

    private static string KindName(string kind)
    {
        return kind == "Mpesa" ? "M-Pesa" : kind;
    }

    private static string Short(string text, int length)
    {
        return text.Length <= length ? text : text[..length];
    }

    private static string Money(decimal value)
    {
        return value < 0m ? $"({(-value).ToString("N2", Culture)})" : value.ToString("N2", Culture);
    }

    private static string Day(DateOnly value)
    {
        return value.ToString("yyyy-MM-dd", Culture);
    }

    private static Color StatusColor(string status)
    {
        return status switch
        {
            "Posted" => Color.Success,
            "Draft" => Color.Warning,
            _ => Color.Default
        };
    }

    private sealed record Confirmation(string Route, string Title, string Detail, string Button, string Success, bool ChangesLedger);

    private sealed class LayoutInput
    {
        public string Delimiter { get; set; } = ",";
        public string DateColumn { get; set; } = "";
        public string DateFormat { get; set; } = "";
        public string DescriptionColumn { get; set; } = "";
        public string? ReferenceColumn
        {
            get; set;
        }
        public bool OneAmountColumn
        {
            get; set;
        }
        public string? AmountColumn
        {
            get; set;
        }
        public string? MoneyInColumn
        {
            get; set;
        }
        public string? MoneyOutColumn
        {
            get; set;
        }
        public string? StatusColumn
        {
            get; set;
        }
        public string? StatusValue
        {
            get; set;
        }

        public static LayoutInput Bank()
        {
            return new LayoutInput
            {
                DateColumn = "Date",
                DateFormat = "dd/MM/yyyy",
                DescriptionColumn = "Description",
                ReferenceColumn = "Reference",
                MoneyInColumn = "Credit",
                MoneyOutColumn = "Debit"
            };
        }

        public static LayoutInput Mpesa()
        {
            return new LayoutInput
            {
                DateColumn = "Completion Time",
                DateFormat = "yyyy-MM-dd HH:mm:ss",
                DescriptionColumn = "Details",
                ReferenceColumn = "Receipt No.",
                MoneyInColumn = "Paid In",
                MoneyOutColumn = "Withdrawn",
                StatusColumn = "Transaction Status",
                StatusValue = "Completed"
            };
        }

        public static LayoutInput From(StatementLayoutDto layout)
        {
            return new LayoutInput
            {
                Delimiter = layout.Delimiter,
                DateColumn = layout.DateColumn,
                DateFormat = layout.DateFormat,
                DescriptionColumn = layout.DescriptionColumn,
                ReferenceColumn = layout.ReferenceColumn,
                OneAmountColumn = layout.AmountColumn is not null,
                AmountColumn = layout.AmountColumn,
                MoneyInColumn = layout.MoneyInColumn,
                MoneyOutColumn = layout.MoneyOutColumn,
                StatusColumn = layout.StatusColumn,
                StatusValue = layout.StatusValue
            };
        }

        public StatementLayoutDto ToDto()
        {
            return new StatementLayoutDto(Delimiter, DateColumn, DateFormat, DescriptionColumn, ReferenceColumn, OneAmountColumn ? AmountColumn : null,
                OneAmountColumn ? null : MoneyInColumn, OneAmountColumn ? null : MoneyOutColumn, StatusColumn, StatusValue);
        }
    }
}
