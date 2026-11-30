using LP.UI.Till.Features.Operations.StockJournal.Contracts.Interfaces;
using LP.UI.Till.Features.Operations.StockJournal.Services;
using LP.UI.Till.Features.Operations.StockAuthority.Contracts.Interfaces;
using LP.UI.Till.Features.Operations.StockAuthority.Services;
using LP.UI.Till;
using LP.UI.Till.Features.Offline.Readiness.Contracts.Interfaces;
using LP.UI.Till.Features.Offline.Readiness.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ITillInventoryJournal,
    BrowserInventoryJournal>();
builder.Services.AddScoped<ITillStockAuthorityStore, BrowserStockAuthorityStore>();
builder.Services.AddScoped<ITillReadinessStore, BrowserTillReadinessStore>();

await builder.Build().RunAsync().ConfigureAwait(true);
