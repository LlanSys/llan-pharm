using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private Guid _reorderLocation, _reorderProduct;
    private long _reorderMinimum, _reorderTarget;
    private ReorderProposalResponse? _proposal;

    private async Task CalculateReorderAsync()
    {
        var route = FormattableString.Invariant(
            $"reorder-proposal?locationId={_reorderLocation:D}&productId={_reorderProduct:D}&minimum={_reorderMinimum}&target={_reorderTarget}");

        var result = await Api.GetAsync<ReorderProposalResponse>(route);
        _proposal = result.Data;

        if (!result.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(result.Message, "Could not calculate a reorder proposal.");
        }
    }

    private void ClearReorder()
    {
        _proposal = null;
    }
}
