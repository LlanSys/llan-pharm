using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.UI.Blazor.Features.Accounting.Ledger.Components;
using LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;
using LP.UI.Blazor.Features.Accounting.Ledger.Models;
using LP.UI.Blazor.Features.Accounting.Ledger.Services;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Pages;

public partial class AccountingLedger : IDisposable
{
    private const string PostAction = "Post Journal";
    private const string ReverseAction = "Reverse Journal";
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
    private static readonly string[] AccountTypes = ["Asset", "Liability", "Equity", "Income", "Expense"];

    [Inject]
    private IAccountingLedgerClient Api { get; set; } = default!;

    [Inject]
    private IAuthSession AuthSession { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    [Inject]
    private IJSRuntime Script { get; set; } = default!;

    private readonly CancellationTokenSource _lifetime = new();
    private bool _busy;
    private string? _message;
    private const string LedgerArea = "ledger";
    private const string StockArea = "stock";
    private const string TaxArea = "tax";
    private const string CashArea = "cash";
    private const string ReceivablesArea = "receivables";
    private const string AssetsArea = "assets";
    private const string CloseArea = "close";
    private string _area = LedgerArea;
    private int _tab;

    private IReadOnlyList<LegalOwnerOptionResponse> _owners = [];
    private IReadOnlyList<BookResponse> _books = [];
    private IReadOnlyList<BranchOptionResponse> _branches = [];
    private IReadOnlyList<AccountResponse> _accounts = [];
    private IReadOnlyList<PostingRoleResponse> _roles = [];
    private IReadOnlyList<PeriodResponse> _periods = [];
    private IReadOnlyList<JournalSummaryResponse> _journals = [];
    private Guid _bookId;

    private Guid _newBookOwnerId;
    private string _newBookCode = "";
    private int _newBookYear;

    private string _status = "";
    private int _journalPage;
    private bool _moreJournals;
    private JournalResponse? _openJournal;

    private bool _drafting;
    private string _kind = "Manual";
    private DateTime? _journalDate;
    private bool _adjustment;
    private string _narration = "";
    private List<JournalLineDraft> _lines = [];

    private PendingAction? _action;
    private DateTime? _actionDate;
    private string _actionReason = "";

    private DateTime? _from;
    private DateTime? _to;
    private Guid? _reportBranchId;
    private TrialBalanceResponse? _trialBalance;
    private bool _beforeClose;
    private Guid _enquiryAccountId;
    private AccountLedgerResponse? _ledger;

    private Guid? _editAccountId;
    private string _accountCode = "";
    private string _accountName = "";
    private string _accountType = "Expense";
    private Guid? _accountParentId;
    private bool _accountIsHeader;
    private bool _accountRequiresBranch;
    private bool _accountActive = true;

    private bool Ready => AuthSession.CurrentUser is { TwoFactorEnabled: true, HasMfaProof: true };

    private DateTime Today => Clock.GetLocalNow().Date;

    private IEnumerable<AccountResponse> PostableManual => _accounts.Where(account => !account.IsHeader && !account.IsControl && account.IsActive);

    private decimal DraftDifference => _lines.Sum(line => line.Debit) - _lines.Sum(line => line.Credit);

    protected override async Task OnInitializedAsync()
    {
        _newBookYear = Today.Year;
        _from = new DateTime(Today.Year, Today.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        _to = Today;

        if (Ready)
        {
            await LoadAsync();
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private bool Can(string permission)
    {
        return AuthSession.HasPermission(permission);
    }

    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var owners = await Api.GetAsync<IReadOnlyList<LegalOwnerOptionResponse>>("legal-owners", _lifetime.Token);
            var books = await Api.GetAsync<IReadOnlyList<BookResponse>>("books", _lifetime.Token);

            if (!Accept(owners) || !Accept(books))
            {
                return;
            }

            _owners = owners.Data ?? [];
            _books = books.Data ?? [];

            if (_books.Count > 0 && _books.All(book => book.Id != _bookId))
            {
                _bookId = _books[0].Id;
            }

            if (_bookId != Guid.Empty)
            {
                await LoadBookAsync();
            }
        });
    }

    private async Task SelectBookAsync(Guid bookId)
    {
        _bookId = bookId;
        _trialBalance = null;
        _ledger = null;
        _openJournal = null;
        _journalPage = 0;
        await RunAsync(LoadBookAsync);
    }

    private async Task LoadBookAsync()
    {
        var branches = await Api.GetAsync<IReadOnlyList<BranchOptionResponse>>($"books/{_bookId:D}/branches", _lifetime.Token);
        var accounts = await Api.GetAsync<IReadOnlyList<AccountResponse>>($"books/{_bookId:D}/accounts", _lifetime.Token);
        var roles = await Api.GetAsync<IReadOnlyList<PostingRoleResponse>>($"books/{_bookId:D}/posting-roles", _lifetime.Token);
        var periods = await Api.GetAsync<IReadOnlyList<PeriodResponse>>($"books/{_bookId:D}/periods", _lifetime.Token);

        if (!Accept(branches) || !Accept(accounts) || !Accept(roles) || !Accept(periods))
        {
            return;
        }

        _branches = branches.Data ?? [];
        _accounts = accounts.Data ?? [];
        _roles = roles.Data ?? [];
        _periods = periods.Data ?? [];
        _valuation = null;
        _valuationBranchId = null;
        _stockPage = 0;
        await LoadJournalsAsync();
        await LoadStockPostingsAsync();
        await LoadWriteDownsAsync();
        await LoadTaxAsync();
        _agedPayables = null;
        _payablesReconciliation = null;
        _statement = null;
        await LoadPayablesAsync();
    }

    private async Task LoadJournalsAsync()
    {
        var status = string.IsNullOrEmpty(_status) ? "" : "&status=" + Uri.EscapeDataString(_status);
        var page = await Api.GetAsync<LedgerPage<JournalSummaryResponse>>($"books/{_bookId:D}/journals?page={_journalPage}{status}", _lifetime.Token);

        if (Accept(page))
        {
            _journals = page.Data!.Items;
            _moreJournals = page.Data.HasMore;
        }
    }

    private async Task StatusAsync(string status)
    {
        _status = status;
        _journalPage = 0;
        await RunAsync(LoadJournalsAsync);
    }

    private async Task JournalPageAsync(int step)
    {
        _journalPage = Math.Max(0, _journalPage + step);
        await RunAsync(LoadJournalsAsync);
    }

    private async Task CreateBookAsync()
    {
        await WriteAsync(() => Api.PostAsync("books", new CreateBookRequest(_newBookOwnerId, _newBookCode.Trim(), _newBookYear), _lifetime.Token),
            "The books are open with the pharmacy chart of accounts.", async id =>
            {
                _bookId = id;
                _newBookOwnerId = Guid.Empty;
                _newBookCode = "";
                await LoadAsync();
            });
    }

    private void StartJournal()
    {
        _drafting = true;
        _kind = "Manual";
        _journalDate = Today;
        _adjustment = false;
        _narration = "";
        _lines = [new(), new()];
    }

    private async Task SaveJournalAsync()
    {
        if (_journalDate is null)
        {
            _message = "Choose the transaction date.";
            return;
        }

        var lines = _lines.Where(line => line.Debit != 0m || line.Credit != 0m)
            .Select(line => new JournalLineRequest(line.AccountId, line.BranchId, line.Debit, line.Credit,
                string.IsNullOrWhiteSpace(line.Narration) ? null : line.Narration.Trim()))
            .ToArray();

        var request = new CreateJournalRequest(_bookId, _kind, DateOnly.FromDateTime(_journalDate.Value), _adjustment, _narration.Trim(), lines);
        await WriteAsync(() => Api.PostAsync("journals", request, _lifetime.Token),
            "The draft is saved. Another person with posting rights must post it.", async _ =>
            {
                _drafting = false;
                _status = "Draft";
                _journalPage = 0;
                await LoadJournalsAsync();
            });
    }

    private async Task ViewJournalAsync(Guid id)
    {
        if (_openJournal?.Summary.Id == id)
        {
            _openJournal = null;
            return;
        }

        await RunAsync(async () =>
        {
            var journal = await Api.GetAsync<JournalResponse>($"journals/{id:D}", _lifetime.Token);

            if (Accept(journal))
            {
                _openJournal = journal.Data;
            }
        });
    }

    private IReadOnlyList<string> JournalActions(JournalSummaryResponse journal)
    {
        var actions = new List<string>();

        if (journal.Status == "Draft" && Can("accounting.post_journals") && !Mine(journal.CreatedBy))
        {
            actions.Add(PostAction);
        }

        if (journal.Status == "Posted" && journal.ReversedById is null && journal.ReversalOfId is null
            && journal.SourceKind is "Manual" or "Opening" && Can("accounting.post_journals"))
        {
            actions.Add(ReverseAction);
        }

        return actions;
    }

    private async Task JournalActionAsync(JournalSummaryResponse journal, string action)
    {
        if (action == PostAction)
        {
            // Posting is final (only a reversing journal undoes it), so it is confirmed first.
            _action = new PendingAction(journal.Id, "Post Journal", "Post", PendingKind.Post,
                $"{journal.TransactionDate:yyyy-MM-dd} · {journal.Total:N2} · {journal.Narration}. Once posted, only a reversing journal can undo it.");
        }
        else if (action == ReverseAction)
        {
            _action = new PendingAction(journal.Id, $"Reverse Journal {journal.Number}", "Reverse", PendingKind.Reverse);
            _actionDate = Today;
            _actionReason = "";
        }
    }

    private async Task DiscardAsync(JournalSummaryResponse journal)
    {
        await WriteAsync(() => Api.PostAsync($"journals/{journal.Id:D}/discard", null, _lifetime.Token),
            "The draft is discarded and kept for the audit trail.", _ => LoadJournalsAsync());
    }

    private async Task ConfirmActionAsync()
    {
        var action = _action!;

        if (await ConfirmPayablesAsync(action))
        {
            return;
        }

        if (action.Kind == PendingKind.Post)
        {
            await WriteAsync(() => Api.PostAsync($"journals/{action.Id:D}/post", null, _lifetime.Token),
                "The journal is posted.", async _ =>
                {
                    _action = null;
                    await LoadBookAsync();
                });

            return;
        }

        if (_actionDate is null)
        {
            _message = "Choose the reversal date.";
            return;
        }

        var request = new ReverseJournalRequest(DateOnly.FromDateTime(_actionDate.Value), _actionReason.Trim());
        await WriteAsync(() => Api.PostAsync($"journals/{action.Id:D}/reverse", request, _lifetime.Token),
            "The reversing journal is posted.", async _ =>
            {
                _action = null;
                await LoadBookAsync();
            });
    }

    private async Task TrialBalanceAsync()
    {
        if (!Range(out var from, out var to))
        {
            return;
        }

        var branch = _reportBranchId is null ? "" : $"&branchId={_reportBranchId:D}";
        await RunAsync(async () =>
        {
            var report = await Api.GetAsync<TrialBalanceResponse>(
                $"books/{_bookId:D}/trial-balance?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&beforeClose={(_beforeClose ? "true" : "false")}{branch}", _lifetime.Token);

            if (Accept(report))
            {
                _trialBalance = report.Data;
            }
        });
    }

    private Task DownloadTrialBalanceAsync()
    {
        var report = _trialBalance!;
        var book = _books.First(item => item.Id == report.BookId);
        List<IReadOnlyList<object?>> rows =
        [
            [book.Name, book.Currency],
            ["Trial balance", report.From, report.To, report.BranchId is null ? "Legal owner" : BranchName(report.BranchId),
                report.BeforeYearEndClose ? "Before the year-end closing journal" : ""],
            .. StatementsAndClose.CutoffRows(report.Cutoff),
            ["Code", "Account", "Type", "Opening Dr", "Opening Cr", "Period Dr", "Period Cr", "Closing Dr", "Closing Cr"],
            .. report.Rows.Select(row => (IReadOnlyList<object?>)[row.Code, row.Name, row.Type, row.OpeningDebit, row.OpeningCredit, row.MovementDebit,
                row.MovementCredit, row.ClosingDebit, row.ClosingCredit]),
            ["", "Totals", "", null, null, null, null, report.TotalClosingDebit, report.TotalClosingCredit]
        ];

        return RunAsync(async () =>
        {
            try
            {
                await ReportDownload.SaveAsync(Script, $"trial-balance-{book.Code}-{report.To:yyyy-MM-dd}.csv", rows, _lifetime.Token);
            }
            catch (JSException)
            {
                _message = "The download could not start. Please try again.";
            }
        });
    }

    private async Task EnquireAsync(Guid accountId)
    {
        _enquiryAccountId = accountId;
        _area = LedgerArea;
        _tab = 2;
        await LedgerAsync();
    }

    private void SelectArea(string area)
    {
        _area = area;
        _tab = 0;
    }

    private async Task LedgerAsync()
    {
        if (!Range(out var from, out var to))
        {
            return;
        }

        var branch = _reportBranchId is null ? "" : $"&branchId={_reportBranchId:D}";
        await RunAsync(async () =>
        {
            var report = await Api.GetAsync<AccountLedgerResponse>(
                $"accounts/{_enquiryAccountId:D}/ledger?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}{branch}", _lifetime.Token);

            if (Accept(report))
            {
                _ledger = report.Data;
            }
        });
    }

    private void EditAccount(AccountResponse account)
    {
        _editAccountId = account.Id;
        _accountName = account.Name;
        _accountIsHeader = account.IsHeader;
        _accountRequiresBranch = account.RequiresBranch;
        _accountActive = account.IsActive;
    }

    private void ClearAccountForm()
    {
        _editAccountId = null;
        _accountCode = "";
        _accountName = "";
        _accountParentId = null;
        _accountIsHeader = false;
        _accountRequiresBranch = false;
        _accountActive = true;
    }

    private async Task SaveAccountAsync()
    {
        if (_editAccountId is { } id)
        {
            await WriteAsync(() => Api.PutAsync($"accounts/{id:D}", new UpdateAccountRequest(_accountName.Trim(), _accountRequiresBranch, _accountActive), _lifetime.Token),
                "The account is updated.", async _ =>
                {
                    ClearAccountForm();
                    await LoadBookAsync();
                });

            return;
        }

        var request = new CreateAccountRequest(_bookId, _accountCode.Trim(), _accountName.Trim(), _accountType, _accountParentId, _accountIsHeader,
            false, _accountRequiresBranch && !_accountIsHeader);

        await WriteAsync(() => Api.PostAsync("accounts", request, _lifetime.Token), "The account is added.", async _ =>
        {
            ClearAccountForm();
            await LoadBookAsync();
        });
    }

    private async Task SetRoleAsync(string role, Guid? chosen)
    {
        if (chosen is not { } accountId)
        {
            return;
        }

        await WriteAsync(() => Api.PutAsync($"books/{_bookId:D}/posting-roles", new SetPostingRoleRequest(role, accountId), _lifetime.Token),
            "The posting role now uses the chosen account for new postings.", _ => LoadBookAsync());
    }

    private async Task CompleteRolesAsync()
    {
        await RunAsync(async () =>
        {
            var result = await Api.PostForAsync<PostingRoleTemplateResponse>($"books/{_bookId:D}/posting-roles/complete", null, _lifetime.Token);

            if (!Accept(result) || result.Data is not { } done)
            {
                return;
            }

            var parts = new List<string> { $"Mapped {done.Mapped.Count} posting role(s) from the pharmacy chart." };

            if (done.AccountsCreated.Count > 0)
            {
                parts.Add($"Added account(s): {string.Join(", ", done.AccountsCreated)}.");
            }

            if (done.Skipped.Count > 0)
            {
                parts.Add($"Left for you to map: {string.Join(" ", done.Skipped)}");
            }

            _message = string.Join(" ", parts);
            await LoadBookAsync();
        });
    }

    private bool Range(out DateOnly from, out DateOnly to)
    {
        from = default;
        to = default;

        if (_from is null || _to is null || _from > _to)
        {
            _message = "Choose a From date on or before the To date.";
            return false;
        }

        from = DateOnly.FromDateTime(_from.Value);
        to = DateOnly.FromDateTime(_to.Value);
        return true;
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

    private async Task WriteAsync(Func<Task<AppResponse<Guid>>> write, string success, Func<Guid, Task> after)
    {
        await RunAsync(async () =>
        {
            var result = await write();

            if (!Accept(result))
            {
                return;
            }

            _message = success;
            await after(result.Data);
        });
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _message = UserMessageSanitizer.Normalize(response.Message, "The accounting request could not be completed.");
        return false;
    }

    private bool Mine(string actor)
    {
        return actor == AuthSession.CurrentUser?.AppUserId;
    }

    private string PreparedAndPosted(string createdBy, string createdByName, string? postedBy, string? postedByName)
    {
        var prepared = "Prepared by " + Person(createdBy, createdByName);
        return postedBy is null ? prepared : $"{prepared}; posted by {Person(postedBy, postedByName)}";
    }

    /// <summary>The signed-in user is "you"; anyone else is named by the API, which never sends an id as a name.</summary>
    private string Person(string? actor, string? name)
    {
        return actor is not null && Mine(actor) ? "you" : name ?? "Unknown user";
    }

    private string BranchName(Guid? id)
    {
        return id is null ? "" : _branches.FirstOrDefault(branch => branch.Id == id)?.Name ?? "Other branch";
    }

    private static string StatusText(JournalSummaryResponse journal)
    {
        return journal.ReversedById is not null ? "Reversed" : journal.ReversalOfId is not null ? "Reversal" : journal.Status;
    }

    private static Color StatusColor(JournalSummaryResponse journal)
    {
        return journal.Status switch
        {
            "Posted" when journal.ReversedById is not null => Color.Default,
            "Posted" => Color.Success,
            "Draft" => Color.Warning,
            _ => Color.Default
        };
    }

    private static string Money(decimal value)
    {
        return value.ToString("N2", Culture);
    }

    private static string Blank(decimal value)
    {
        return value == 0m ? "" : Money(value);
    }

    private static string Signed(decimal value)
    {
        return value < 0m ? $"({Money(-value)})" : Money(value);
    }

    private enum PendingKind
    {
        Post, Reverse, PostSupplierDocument, PostSupplierPayment
    }

    private sealed record PendingAction(Guid Id, string Title, string Confirm, PendingKind Kind, string? Detail = null)
    {
        public bool NeedsDate => Kind == PendingKind.Reverse;
        public bool NeedsReason => Kind == PendingKind.Reverse;
    }
}
