extern alias UiAssembly;
using System.Net.Http.Json;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.SharedKernel.Features.Operations.ProfessionalAccess.Dtos;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Services;
using NSubstitute;
using ProfessionalPage = UiAssembly::LP.UI.Blazor.Features.Operations.ProfessionalAccess.Pages.ProfessionalAccess;
using ProfessionalClient = UiAssembly::LP.UI.Blazor.Features.Operations.ProfessionalAccess.Contracts.Interfaces.IProfessionalAccessClient;
using AuthSession = UiAssembly::LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces.IAuthSession;
using PresentationPreferences = UiAssembly::LP.UI.Blazor.Features.Shared.OrgSettings.PresentationPreferences;
namespace LP.Tests.Integration.Features.Operations;

public sealed partial class StockFoundationTests
{
    [Fact]
    [Trait("Category", "ProfessionalAcceptance")]
    public async Task ProfessionalWorkspaceRendersActualReviewedEvidenceAndIndependentPolicyState()
    {
        using var f = await ProfessionalSetup();
        async Task<string> RenderAsync(HttpClient client, string actorId, string permissions)
        {
            var auth = Substitute.For<AuthSession>();
            auth.CurrentUser.Returns(new CurrentUserResponse(actorId, f.Data.Tenant, "review-admin", "review-admin@example.test", "Synthetic", "Reviewer", "", true, true, true, null, [], []) { HasMfaProof = true });
            auth.IsAuthenticated.Returns(true);
            auth.IsInitialized.Returns(true);
            auth.HasPermission(Arg.Any<string>()).Returns(call => permissions.Split(',').Contains(call.Arg<string>(), StringComparer.Ordinal));
            var registrations = new ServiceCollection().AddLogging();
            registrations.AddMudServices();
            registrations.AddSingleton(auth);
            registrations.AddSingleton<PresentationPreferences>();
            registrations.AddSingleton<TimeProvider>(f.Clock);
            registrations.AddSingleton<NavigationManager>(new TestNavigation());
            registrations.AddSingleton<IJSRuntime>(new TestJavascript());
            registrations.AddSingleton<ProfessionalClient>(new ProfessionalApiClient(client));
            await using var services = registrations.BuildServiceProvider();
            await using var renderer = new HtmlRenderer(services, services.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());
            return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<ProfessionalPageHarness>()).ToHtmlString());
        }
        var html = await RenderAsync(f.Manager.Client, f.Manager.ActorId, ProfessionalPermissions);
        Assert.Contains("Professional Access", html, StringComparison.Ordinal);
        Assert.Contains(f.Reviewer.ActorId, html, StringComparison.Ordinal);
        Assert.Contains("Synthetic independent licence review", html, StringComparison.Ordinal);
        Assert.Contains("Synthetic premises review", html, StringComparison.Ordinal);
        Assert.Contains("Approved - Check Current Evidence", html, StringComparison.Ordinal);
        Assert.Contains("Offline professional workflows are not enabled", html, StringComparison.Ordinal);
        var own = await RenderAsync(f.Reviewer.Client, f.Reviewer.ActorId, "professional.access,professional.approve,professional.review," +
                "professional.substitute,professional.release,professional.restricted");

        Assert.Contains("My Designated Policy Reviews", own, StringComparison.Ordinal);
        Assert.Contains(f.Policy.ToString("D"), own, StringComparison.Ordinal);
        Assert.DoesNotContain("Reviewed Personal Licence Evidence", own, StringComparison.Ordinal);
        Assert.DoesNotContain(f.Tech.ActorId, own, StringComparison.Ordinal);
        var root = new DirectoryInfo(AppContext.BaseDirectory);

        while (root is not null && !File.Exists(Path.Combine(root.FullName, "LlanPharm.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var folder = Path.Combine(root.FullName, "tmp", "verification", "professional-access");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "management.html"), html);
        await File.WriteAllTextAsync(Path.Combine(folder, "self-review.html"), own);
    }
    private sealed class ProfessionalPageHarness : ComponentBase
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
            builder.OpenComponent<ProfessionalPage>(4);
            builder.CloseComponent();
        }
    }
    private sealed class ProfessionalApiClient(HttpClient api) : ProfessionalClient
    {
        public async Task<AppResponse<PageResponse<T>>> ListAsync<T>(string resource, int page, CancellationToken ct)
        {
            using var response = await api.GetAsync(ProfessionalRoot + resource + "?page=" + page, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AppResponse<PageResponse<T>>>(ct))!;
        }
        public async Task<AppResponse<Guid>> WriteAsync<T>(string resource, T request, CancellationToken ct)
        {
            using var response = await api.PostAsJsonAsync(ProfessionalRoot + resource, request, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AppResponse<Guid>>(ct))!;
        }
        public async Task<AppResponse<ProfessionalAccessDecision>> AssessAsync(Guid branchId, string action, CancellationToken ct)
        {
            using var response = await api.PostAsync(ProfessionalRoot + $"branches/{branchId:D}/assess-{action}", null, ct);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AppResponse<ProfessionalAccessDecision>>(ct))!;
        }
    }
}
