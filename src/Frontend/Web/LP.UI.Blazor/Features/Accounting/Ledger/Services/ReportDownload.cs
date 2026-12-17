using System.Text;
using LP.SharedKernel.Features.Accounting.Ledger;
using Microsoft.JSInterop;

namespace LP.UI.Blazor.Features.Accounting.Ledger.Services;

/// <summary>Sends a report to the browser as a CSV file. The byte-order mark makes spreadsheets read it as UTF-8.</summary>
internal static class ReportDownload
{
    public static async Task SaveAsync(IJSRuntime script, string fileName, IEnumerable<IReadOnlyList<object?>> rows, CancellationToken ct)
    {
        var content = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(ReportCsv.Build(rows))).ToArray();
        await using var module = await script.InvokeAsync<IJSObjectReference>("import", ct, "./js/documentDownload.js");
        using var stream = new MemoryStream(content, writable: false);
        using var reference = new DotNetStreamReference(stream);
        await module.InvokeVoidAsync("download", ct, fileName, "text/csv", reference);
    }
}
