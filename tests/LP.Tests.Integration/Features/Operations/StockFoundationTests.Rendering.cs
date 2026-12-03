extern alias UiAssembly;

using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Rendering;
using MudBlazor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using MudBlazor.Services;
using NSubstitute;
using PresentationPreferences = UiAssembly::LP.UI.Blazor.Features.Shared.OrgSettings.PresentationPreferences;
using StaffPage = UiAssembly::LP.UI.Blazor.Features.Operations.StockJournal.Pages.OfflineStaffAccess;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using StockPage = UiAssembly::LP.UI.Blazor.Features.Operations.StockFoundation.Pages.CatalogStock;
using StockClient = UiAssembly::LP.UI.Blazor.Features.Operations.StockFoundation.Contracts.Interfaces.IStockFoundationClient;
using AuthSession = UiAssembly::LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces.IAuthSession;
using StockCsv = UiAssembly::LP.UI.Blazor.Features.Operations.StockFoundation.Services.OpeningStockCsv;

namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    public async Task ActualStockPageRendersRealApiDataAndCsvHandlesQuotedFields()
    {
        using var data = await Prepare();
        await Open(data, 20);
        using var device = await RegisterDevice(data, "Rendered return till");
        var (window, ids) = await BudgetWindow(data, device, 5);
        await Post(data.Creator, "authority/unused-returns", new CompleteUnusedBudgetReturnRequest(
            await ReturnProof(device, data.Tenant, window, ids), "Rendered review evidence"));

        using var staff = await NewJournalStaff(data);
        await Post(data.Creator, "authority/staff-assignments", new AssignOfflineStaffRequest(Guid.CreateVersion7(), data.BranchId, staff.ActorId, "Rendered staff assignment"));
        var inventoryWindow = Guid.CreateVersion7();
        await Post(data.Creator, "authority/windows", new OpenAuthorityWindowRequest(inventoryWindow, device.Id, "RENDERED-INVENTORY", 720, true));
        await Post(data.Creator, "authority/allocations", new IssueStockAllocationRequest(Guid.CreateVersion7(), inventoryWindow, data.LocationId, data.BatchId, 3, "RENDERED-CONSUMABLE"));
        var auth = Substitute.For<AuthSession>();
        auth.CurrentUser.Returns(new CurrentUserResponse("stock-reviewer", data.Tenant, "reviewer", "reviewer@example.test", "Review", "User", "", true, true, true, null, [], []) { HasMfaProof = true });
        auth.IsAuthenticated.Returns(true);
        auth.IsInitialized.Returns(true);
        auth.HasPermission(Arg.Any<string>()).Returns(call => Permissions.Split(',').Contains(call.Arg<string>(), StringComparer.Ordinal));
        var registrations = new ServiceCollection().AddLogging();
        registrations.AddMudServices();
        registrations.AddSingleton(auth);
        registrations.AddSingleton<PresentationPreferences>();
        registrations.AddSingleton(TimeProvider.System);
        registrations.AddSingleton<NavigationManager>(new TestNavigation());
        registrations.AddSingleton<IJSRuntime>(new TestJavascript());
        registrations.AddSingleton<StockClient>(new ApiBackedStockClient(data.Reviewer));
        await using var services = registrations.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<StockPageHarness>()).ToHtmlString());
        Assert.Contains("Catalog", html, StringComparison.Ordinal);
        Assert.Contains("Synthetic owner", html, StringComparison.Ordinal);
        Assert.Contains("Source store", html, StringComparison.Ordinal);
        Assert.Contains("Reconciliation", html, StringComparison.Ordinal);
        Assert.Contains("Stocktakes", html, StringComparison.Ordinal);
        Assert.Contains("Reorder Proposals", html, StringComparison.Ordinal);
        Assert.Contains("Till Allocations", html, StringComparison.Ordinal);
        Assert.Contains("Rendered review evidence", html, StringComparison.Ordinal);
        Assert.Contains("Unallocated", html, StringComparison.Ordinal);
        Assert.Contains(staff.ActorId, html, StringComparison.Ordinal);
        Assert.Contains("Inventory Journal Reconciliation", html, StringComparison.Ordinal);
        Assert.Contains("RENDERED-CONSUMABLE", html, StringComparison.Ordinal);
        var staffHtml = await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<StaffPage>()).ToHtmlString());
        Assert.Contains("stock-reviewer", staffHtml, StringComparison.Ordinal);
        Assert.Contains("Authorize My Shift Key", staffHtml, StringComparison.Ordinal);
        var repository = new DirectoryInfo(AppContext.BaseDirectory);

        while (repository is not null && !File.Exists(Path.Combine(repository.FullName, "LlanPharm.slnx")))
        {
            repository = repository.Parent;
        }

        Assert.NotNull(repository);
        var folder = Path.Combine(repository.FullName, "tmp", "verification", "stock");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "stock-workspace.html"), html);
        await File.WriteAllTextAsync(Path.Combine(folder, "offline-staff-access.html"), staffHtml);
        var csv = StockCsv.Read(new StringReader("Sku,Lot,ExpiryDate,BaseQuantity,BaseUnitCost\nSYN,\"LOT,QUOTED\",2030-12-31,10,2.5\n"));
        Assert.Equal("LOT,QUOTED", Assert.Single(csv).Lot);
        Assert.Throws<FormatException>(() => StockCsv.Read(new StringReader("Sku,Lot,ExpiryDate,BaseQuantity,BaseUnitCost\nSYN,LOT,wrong,1,1\n")));
    }

    private sealed class StockPageHarness : ComponentBase
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<MudThemeProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<MudPopoverProvider>(1);
            builder.CloseComponent();
            builder.OpenComponent<MudDialogProvider>(2);
            builder.CloseComponent();
            builder.OpenComponent<MudSnackbarProvider>(3);
            builder.CloseComponent();
            builder.OpenComponent<StockPage>(4);
            builder.CloseComponent();
        }
    }

    private sealed class ApiBackedStockClient(HttpClient api) : StockClient
    {
        public async Task<AppResponse<T>> GetAsync<T>(string resource, CancellationToken ct = default)
        {
            return (await api.GetFromJsonAsync<AppResponse<T>>(Root + resource, ct))!;
        }
        public async Task<AppResponse<PageResponse<T>>> ListAsync<T>(string resource, string query = "", CancellationToken ct = default)
        {
            using var response = await api.GetAsync(Root + resource + query, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AppResponse<PageResponse<T>>>(ct))!;
        }

        public async Task<AppResponse<Guid>> WriteAsync<T>(string resource, T request, CancellationToken ct = default)
        {
            using var response = await api.PostAsJsonAsync(Root + resource, request, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>(ct))!;
        }

        public async Task<AppResponse<Guid>> IssueAsync(Guid transferId, CancellationToken ct = default)
        {
            using var response = await api.PostAsync(Root + $"transfers/{transferId:D}/issue", null, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>(ct))!;
        }

        public async Task<AppResponse<PackResponse>> ScanAsync(string barcode, CancellationToken ct = default)
        {
            return (await api.GetFromJsonAsync<AppResponse<PackResponse>>(Root + "barcode?code=" + Uri.EscapeDataString(barcode), ct))!;
        }
    }

    private sealed class TestNavigation : NavigationManager
    {
        public TestNavigation()
        {
            Initialize("http://localhost/", "http://localhost/operations/stock");
        }
    }

    private sealed class TestJavascript : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args)
        {
            return ValueTask.FromResult(default(T)!);
        }

        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args)
        {
            return ValueTask.FromResult(default(T)!);
        }
    }
}
