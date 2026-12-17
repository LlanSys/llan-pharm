using System.Globalization;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using LP.UI.Blazor.Features.Accounting.Ledger.Contracts.Interfaces;
using LP.UI.Blazor.Features.Accounting.Ledger.Services;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Components;

/// <summary>
/// The profit and loss, the balance sheet, and the close of periods and years. A close shows its checklist first; closing despite
/// failed checks needs its own permission and a reason, and closing a year needs another.
/// </summary>
public partial class StatementsAndClose : IDisposable
{
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    [Inject]
    private IAccountingLedgerClient Api { get; set; } = default!;

    [Inject]
    private IAuthSession AuthSession { get; set; } = default!;

    [Inject]
    private IJSRuntime Script { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    [Parameter, EditorRequired]
    public BookResponse Book { get; set; } = default!;

    [Parameter, EditorRequired]
    public IReadOnlyList<PeriodResponse> Periods { get; set; } = [];

    [Parameter, EditorRequired]
    public IReadOnlyList<BranchOptionResponse> Branches { get; set; } = [];

    /// <summary>Raised after a period changes, so the page reloads its periods and journals.</summary>
    [Parameter]
    public EventCallback OnChanged
    {
        get; set;
    }

    /// <summary>Opens the account enquiry for an account of a report.</summary>
    [Parameter]
    public EventCallback<Guid> OnEnquire
    {
        get; set;
    }

    private readonly CancellationTokenSource _lifetime = new();
    private Guid _loadedBookId;
    private bool _busy;
    private string? _message;
    private int _tab;

    private Guid _profitPeriodId;
    private Guid? _branchId;
    private ProfitAndLossResponse? _profit;
    private DateTime? _asAt;
    private BalanceSheetResponse? _balance;

    private CloseChecklistResponse? _checklist;
    private PeriodResponse? _reopening;
    private string _reason = "";
    private bool _confirmed;
    private Guid? _historyPeriodId;
    private IReadOnlyList<PeriodEventResponse> _history = [];

    private bool CanManage => AuthSession.HasPermission("accounting.manage_periods");

    private bool CanOverride => AuthSession.HasPermission("accounting.override_close");

    private bool CanClose => _checklist?.Number == 13 ? AuthSession.HasPermission("accounting.close_year") : CanManage;

    /// <summary>Whether the signed-in user could finish this close, once any reason is given.</summary>
    private bool CanConfirm => CanClose && _checklist is { } checklist && (checklist.IsReady || (checklist.CanOverride && CanOverride));

    private int NextYear => Periods.Count == 0 ? Clock.GetLocalNow().Year : Periods.Max(period => period.Year) + 1;

    protected override void OnParametersSet()
    {
        if (Book.Id == _loadedBookId)
        {
            return;
        }

        _loadedBookId = Book.Id;
        var today = Clock.GetLocalNow().Date;
        var day = DateOnly.FromDateTime(today);
        _asAt = today;
        _branchId = null;
        _profit = null;
        _balance = null;
        _checklist = null;
        _reopening = null;
        _historyPeriodId = null;
        _profitPeriodId = (Periods.FirstOrDefault(period => period.Number != 13 && period.StartDate <= day && period.EndDate >= day)
            ?? Periods.FirstOrDefault())?.Id ?? Guid.Empty;
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task RunProfitAsync()
    {
        if (Periods.FirstOrDefault(item => item.Id == _profitPeriodId) is not { } period)
        {
            _message = "Choose a period.";
            return;
        }

        await RunAsync(async () =>
        {
            var report = await Api.GetAsync<ProfitAndLossResponse>(
                $"books/{Book.Id:D}/profit-and-loss?year={period.Year}&period={period.Number}{BranchQuery()}", _lifetime.Token);

            if (Accept(report))
            {
                _profit = report.Data;
            }
        });
    }

    private async Task RunBalanceAsync()
    {
        if (_asAt is not { } date)
        {
            _message = "Choose a date.";
            return;
        }

        await RunAsync(async () =>
        {
            var report = await Api.GetAsync<BalanceSheetResponse>(
                $"books/{Book.Id:D}/balance-sheet?asAt={Day(DateOnly.FromDateTime(date))}{BranchQuery()}", _lifetime.Token);

            if (Accept(report))
            {
                _balance = report.Data;
            }
        });
    }

    private Task DownloadProfitAsync()
    {
        var report = _profit!;
        List<IReadOnlyList<object?>> rows =
        [
            [Book.Name, Book.Currency],
            ["Profit and loss", PeriodName(report.Year, report.PeriodNumber), report.BranchId is null ? "Legal owner" : BranchName(report.BranchId)],
            .. CutoffRows(report.Cutoff),
            ["Section", "Code", "Account", .. ProfitHeadings(report)]
        ];

        void Section(string name, string section, string total, ProfitFigures figures)
        {
            rows.AddRange(report.Rows.Where(row => row.Section == section).Select(row => Line(name, row.Code, row.Name, row.Figures)));
            rows.Add(Line(name, "", total, figures));
        }

        Section("Income", ProfitAndLossSections.Income, "Total Income", report.Income);
        Section("Cost of sales", ProfitAndLossSections.CostOfSales, "Total Cost Of Sales", report.CostOfSales);
        rows.Add(Line("", "", "Gross Profit", report.GrossProfit));
        Section("Operating expenses", ProfitAndLossSections.OperatingExpenses, "Total Operating Expenses", report.OperatingExpenses);
        rows.Add(Line("", "", "Net Profit", report.NetProfit));
        return SaveAsync($"profit-and-loss-{Book.Code}-{PeriodName(report.Year, report.PeriodNumber)}.csv", rows);
    }

    private Task DownloadBalanceAsync()
    {
        var report = _balance!;
        List<IReadOnlyList<object?>> rows =
        [
            [Book.Name, Book.Currency],
            ["Balance sheet", report.AsAt, report.BranchId is null ? "Legal owner" : BranchName(report.BranchId)],
            .. CutoffRows(report.Cutoff),
            ["Section", "Code", "Account", report.AsAt, report.ComparativeAsAt]
        ];

        void Section(string section, decimal amount, decimal comparative)
        {
            rows.AddRange(report.Rows.Where(row => row.Section == section)
                .Select(row => (IReadOnlyList<object?>)[section, row.Code, row.Name, row.Amount, row.Comparative]));

            rows.Add([section, "", $"Total {section}", amount, comparative]);
        }

        Section(BalanceSheetSections.Assets, report.Totals.Assets, report.Comparative.Assets);
        Section(BalanceSheetSections.Liabilities, report.Totals.Liabilities, report.Comparative.Liabilities);
        Section(BalanceSheetSections.Equity, report.Totals.Equity, report.Comparative.Equity);
        return SaveAsync($"balance-sheet-{Book.Code}-{Day(report.AsAt)}.csv", rows);
    }

    /// <summary>A file leaves the page, so it carries the same warning about what is missing.</summary>
    internal static IEnumerable<IReadOnlyList<object?>> CutoffRows(ReportCutoffResponse cutoff)
    {
        yield return ["Run at (UTC)", cutoff.GeneratedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", Culture), "Last journal", cutoff.LastJournalNumber];
        yield return ["Postings waiting", cutoff.PendingPostings, "Postings refused", cutoff.FailedPostings, "Drafts", cutoff.Drafts, "Late journals",
            cutoff.LateJournals];
        yield return ["Open periods", string.Join(' ', cutoff.OpenPeriods)];
        yield return [];
    }

    private Task SaveAsync(string fileName, IEnumerable<IReadOnlyList<object?>> rows)
    {
        return RunAsync(async () =>
        {
            try
            {
                await ReportDownload.SaveAsync(Script, fileName, rows, _lifetime.Token);
            }
            catch (JSException)
            {
                _message = "The download could not start. Please try again.";
            }
        });
    }

    private async Task CheckAsync(PeriodResponse period)
    {
        _reopening = null;
        _reason = "";
        _confirmed = false;
        await RunAsync(() => LoadChecklistAsync(period.Id));
    }

    private async Task LoadChecklistAsync(Guid periodId)
    {
        var result = await Api.GetAsync<CloseChecklistResponse>($"periods/{periodId:D}/close-checklist", _lifetime.Token);

        if (Accept(result))
        {
            _checklist = result.Data;
        }
    }

    private async Task CloseAsync()
    {
        var checklist = _checklist!;
        var isYear = checklist.Number == 13;
        var resource = isYear ? $"books/{Book.Id:D}/fiscal-years/{checklist.Year}/close" : $"periods/{checklist.PeriodId:D}/close";
        var success = isYear
            ? $"Fiscal year {checklist.Year} is closed and its periods are locked."
            : $"{PeriodName(checklist.Year, checklist.Number)} is closed. Later stock, sales and settlements dated in it post into the next open period.";

        await RunAsync(async () =>
        {
            var result = checklist.IsReady
                ? await Api.PostAsync(resource, null, _lifetime.Token)
                : await Api.PostAsync(resource + "-override", new CloseOverrideRequest(_reason.Trim()), _lifetime.Token);

            if (!Accept(result))
            {
                // Something changed since the list was shown, so show it as it is now.
                await LoadChecklistAsync(checklist.PeriodId);
                return;
            }

            _checklist = null;
            await ChangedAsync(success);
        });
    }

    private void AskReopen(PeriodResponse period)
    {
        _checklist = null;
        _reopening = period;
        _reason = "";
    }

    private async Task ReopenAsync()
    {
        var period = _reopening!;
        await RunAsync(async () =>
        {
            if (Accept(await Api.PostAsync($"periods/{period.Id:D}/reopen", new ReopenPeriodRequest(_reason.Trim()), _lifetime.Token)))
            {
                _reopening = null;
                await ChangedAsync($"{PeriodName(period)} is open again. The reason is in its history.");
            }
        });
    }

    private async Task OpenNextYearAsync()
    {
        var year = NextYear;
        await RunAsync(async () =>
        {
            if (Accept(await Api.PostAsync($"books/{Book.Id:D}/fiscal-years", new OpenFiscalYearRequest(year), _lifetime.Token)))
            {
                await ChangedAsync($"Fiscal year {year} is open with 13 periods.");
            }
        });
    }

    private async Task ToggleHistoryAsync(PeriodResponse period)
    {
        if (_historyPeriodId == period.Id)
        {
            _historyPeriodId = null;
            return;
        }

        await RunAsync(async () =>
        {
            var result = await Api.GetAsync<IReadOnlyList<PeriodEventResponse>>($"periods/{period.Id:D}/history", _lifetime.Token);

            if (Accept(result))
            {
                _history = result.Data ?? [];
                _historyPeriodId = period.Id;
            }
        });
    }

    /// <summary>Reports and open history describe the books before the change, so they are cleared.</summary>
    private async Task ChangedAsync(string message)
    {
        _message = message;
        _historyPeriodId = null;
        _profit = null;
        _balance = null;
        await OnChanged.InvokeAsync();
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

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _message = UserMessageSanitizer.Normalize(response.Message, "The accounting request could not be completed.");
        return false;
    }

    private string BranchQuery()
    {
        return _branchId is { } id ? $"&branchId={id:D}" : "";
    }

    private string BranchName(Guid? id)
    {
        return Branches.FirstOrDefault(branch => branch.Id == id)?.Name ?? "Other branch";
    }

    private string ProfitTitle(ProfitAndLossResponse report)
    {
        return report.BranchId is null ? "Legal owner" : BranchName(report.BranchId);
    }

    private static string[] ProfitHeadings(ProfitAndLossResponse report)
    {
        var previous = report.PeriodNumber == 1 ? PeriodName(report.Year - 1, 12) : PeriodName(report.Year, report.PeriodNumber - 1);
        return [PeriodName(report.Year, report.PeriodNumber), previous, $"{report.Year} To Date", $"{report.Year - 1} To Same Period"];
    }

    private static IReadOnlyList<object?> Line(string section, string code, string name, ProfitFigures figures)
    {
        return [section, code, name, figures.Period, figures.PreviousPeriod, figures.YearToDate, figures.PreviousYearToDate];
    }

    private static decimal[] Values(ProfitFigures figures)
    {
        return [figures.Period, figures.PreviousPeriod, figures.YearToDate, figures.PreviousYearToDate];
    }

    private string Person(PeriodEventResponse item)
    {
        return item.By == AuthSession.CurrentUser?.AppUserId ? "you" : item.ByName;
    }

    private static string EventName(PeriodEventResponse item)
    {
        var name = item.Kind switch
        {
            "Reopened" => "Reopened",
            "YearClosed" => "Year closed",
            _ => "Closed"
        };

        return item.Exceptions.Count == 0 ? name : $"{name} despite {item.Exceptions.Count} failed check(s)";
    }

    private static Color CheckColor(string status)
    {
        return status switch
        {
            CloseCheckStatuses.Passed => Color.Success,
            CloseCheckStatuses.Failed => Color.Error,
            _ => Color.Warning
        };
    }

    private static string PeriodName(PeriodResponse period)
    {
        return PeriodName(period.Year, period.Number);
    }

    private static string PeriodName(int year, int number)
    {
        return string.Create(Culture, $"{year}-{number:00}");
    }

    private static string Day(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", Culture);
    }

    private static string Money(decimal value)
    {
        return value.ToString("N2", Culture);
    }

    private static string Signed(decimal value)
    {
        return value < 0m ? $"({Money(-value)})" : Money(value);
    }
}
