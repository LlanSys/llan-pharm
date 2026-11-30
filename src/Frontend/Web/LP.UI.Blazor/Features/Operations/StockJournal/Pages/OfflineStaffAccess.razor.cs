using System.Text;
using System.Text.Json;
using LP.SharedKernel.Features.Operations.StockJournal.Dtos;
using LP.SharedKernel.Features.Operations.StockAuthority.Dtos;
namespace LP.UI.Blazor.Features.Operations.StockJournal.Pages;

public partial class OfflineStaffAccess
{
    private string _handoff = "";
    private string? _response, _message;
    private bool _busy;
    private async Task AuthorizeAsync()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        _message = null;
        _response = null;

        try
        {
            if (_handoff.Length > 6000)
            {
                _message = "The handoff exceeds its supported size.";
                return;
            }
            var request = JsonSerializer.Deserialize<StaffKeyRequest>(Convert.FromBase64String(_handoff.Trim()), JsonSerializerOptions.Web);

            if (request is null)
            {
                _message = "Paste the handoff from your registered till.";
                return;
            }
            var result = await Api.WriteAsync("authority/staff-authorities", request).ConfigureAwait(true);

            if (!result.IsSuccess)
            {
                _message = "Authorization did not complete. Check MFA, stock.consume permission, branch assignment and the fresh till handoff.";
                return;
            }
            var signed = await Api.GetAsync<StockSignedEnvelope>($"authority/staff-authorities/{result.Data:D}").ConfigureAwait(true);

            if (!signed.IsSuccess || signed.Data is null)
            {
                _message = "The committed authorization could not be read. Retry this same handoff to obtain it.";
                return;
            }
            _response = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(signed.Data, JsonSerializerOptions.Web)));
            _message = "Your bounded staff authority is ready. Copy the signed response back to the till.";
        }
        catch (Exception error) when (error is FormatException or JsonException)
        { /* Handoffs contain proof material; translate malformed input without logging it. */
            _message = "The handoff is invalid. Prepare or renew it at the till.";
        }
        finally { _busy = false; }
    }
}
