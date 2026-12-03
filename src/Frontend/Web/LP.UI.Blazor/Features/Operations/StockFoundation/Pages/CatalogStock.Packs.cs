using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private int _packPage;
    private bool _showEndedPacks;
    private bool _morePackRows;
    private Guid _packProduct;
    private IReadOnlyList<PackResponse> _packRows = [];
    private PackResponse? _selectedPackHistory;

    private async Task RefreshPacksAsync()
    {
        if (_packProduct != _productId)
        {
            _packProduct = _productId;
            _packPage = 0;
            _selectedPackHistory = null;
        }

        var active = await Api.ListAsync<PackResponse>("packs", PackFilter(0));
        _packs = active.Data?.Items ?? [];

        if (!active.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(active.Message, "Could not load current packs.");
        }

        if (!_showEndedPacks && _packPage == 0)
        {
            _packRows = _packs;
            _morePackRows = active.Data?.HasMore == true;
        }
        else
        {
            await LoadPackPageAsync();
        }

        if (_selectedPackHistory is { } selected)
        {
            _selectedPackHistory = _packRows.FirstOrDefault(row => row.Id == selected.Id) ?? selected;
        }
    }

    private string PackFilter(int page)
    {
        return _productId == Guid.Empty ? $"?page={page}" : $"?page={page}&productId={_productId:D}";
    }

    private async Task LoadPackPageAsync()
    {
        var query = PackFilter(_packPage) + (_showEndedPacks ? "&includeEnded=true" : "");
        var response = await Api.ListAsync<PackResponse>("packs", query);
        _packRows = response.Data?.Items ?? [];
        _morePackRows = response.Data?.HasMore == true;

        if (!response.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(response.Message, "Could not load the pack history.");
        }
    }

    private async Task ResetPackPageAsync()
    {
        _packPage = 0;
        _selectedPackHistory = null;
        await LoadPackPageAsync();
    }

    private async Task MovePackPageAsync(int direction)
    {
        _packPage += direction;
        _selectedPackHistory = null;
        await LoadPackPageAsync();
    }

    private void SelectPackHistory(PackResponse pack)
    {
        _selectedPackHistory = _selectedPackHistory?.Id == pack.Id ? null : pack;
    }
}
