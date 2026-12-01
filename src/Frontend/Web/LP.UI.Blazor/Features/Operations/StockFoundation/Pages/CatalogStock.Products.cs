using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.Shared.Messaging;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Pages;

public partial class CatalogStock
{
    private ProductResponse? _productChangeTarget;
    private IReadOnlyList<CatalogProductChangeResponse> _productChanges = [];
    private CatalogProductChangeResponse? _productReview;
    private ProposeCatalogProductChangeRequest? _productChangeAttempt;
    private (Guid ChangeId, ReviewCatalogProductChangeRequest Request)? _productReviewAttempt;
    private string _productChangeAction = "Revise", _productChangeReason = "", _productReviewEvidence = "";
    private string _changedName = "", _changedSource = "", _changedSourceVersion = "", _changedPermittedUse = "";
    private bool _changedAllowsUndated, _changedAllowsOpenedReview, _moreProductChanges;
    private long? _changedContainerUnits, _changedSupplyPackUnits;
    private int _productChangePage;
    private Guid? _undatedForProduct;

    private bool CanEnterUndatedLot => _products.Any(x => x.Id == _productId && x.ApprovedBy is not null
        && x.RetiredAt is null && x.AllowsUndatedLots);

    private bool BatchUndated
    {
        get => CanEnterUndatedLot && _undatedForProduct == _productId;
        set => _undatedForProduct = value ? _productId : null;
    }

    private static string ExpiryLabel(DateOnly? date)
    {
        return date?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "Expiry not applicable";
    }

    private async Task ProductActionAsync(ProductResponse product, string action)
    {
        if (action == "Approve Product")
        {
            await ApproveAsync("products", product.Id);
            return;
        }

        CloseProductChanges();
        _productChangeTarget = product;
        ResetProductTerms(product);
        await LoadProductChangesAsync(0);
    }

    private void ResetProductTerms(ProductResponse product)
    {
        _changedName = product.Name;
        _changedSource = product.Source;
        _changedSourceVersion = product.SourceVersion;
        _changedPermittedUse = product.PermittedUse;
        _changedAllowsUndated = product.AllowsUndatedLots;
        _changedContainerUnits = product.SealedContainerUnits;
        _changedSupplyPackUnits = product.SupplyPackUnits;
        _changedAllowsOpenedReview = product.AllowsOpenedContainerReview;
    }

    private async Task LoadProductChangesAsync(int page)
    {
        if (_productChangeTarget is not { } target)
        {
            return;
        }

        _productReview = null;
        _productChangeTarget = _products.FirstOrDefault(x => x.Id == target.Id) ?? target;
        var response = await Api.ListAsync<CatalogProductChangeResponse>($"products/{target.Id:D}/changes", $"?page={page}");
        _productChanges = response.Data?.Items ?? [];
        _moreProductChanges = response.Data?.HasMore == true;
        _productChangePage = page;

        if (!response.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(response.Message, "Could not load product changes.");
        }
    }

    private async Task ProposeProductChangeAsync()
    {
        if (_productChangeTarget is not { RetiredAt: null } target || !Can("catalog.manage"))
        {
            return;
        }

        var terms = _productChangeAction == "Revise" ? new CatalogProductTerms(_changedName.Trim(),
            _changedSource.Trim(), _changedSourceVersion.Trim(), _changedPermittedUse.Trim(), _changedAllowsUndated,
            _changedContainerUnits, _changedSupplyPackUnits, _changedAllowsOpenedReview) : null;

        var request = new ProposeCatalogProductChangeRequest(Guid.Empty, target.Version, _productChangeAction,
            terms, _productChangeReason.Trim());

        if (_productChangeAttempt is null || (_productChangeAttempt with { OperationId = Guid.Empty }) != request)
        {
            _productChangeAttempt = request with { OperationId = Guid.CreateVersion7() };
        }

        if (await ChangeAsync($"products/{target.Id:D}/changes", _productChangeAttempt))
        {
            _productChangeAttempt = null;
            _productChangeReason = "";
            await LoadProductChangesAsync(0);
        }
    }

    private bool CanReviewProductChange(CatalogProductChangeResponse change)
    {
        return change.Approved is null && !Mine(change.PreparedBy) && Can("catalog.approve");
    }

    private void SelectProductReview(CatalogProductChangeResponse change)
    {
        _productReview = change;
        _productReviewEvidence = "";
    }

    private async Task ReviewProductChangeAsync(bool approve)
    {
        if (_productChangeTarget is not { } target || _productReview is not { } change || !CanReviewProductChange(change))
        {
            return;
        }

        var request = new ReviewCatalogProductChangeRequest(Guid.Empty, approve, _productReviewEvidence.Trim());

        if (_productReviewAttempt is not { } prior || prior.ChangeId != change.Id || (prior.Request with { OperationId = Guid.Empty }) != request)
        {
            _productReviewAttempt = (change.Id, request with { OperationId = Guid.CreateVersion7() });
        }

        if (await ChangeAsync($"products/{target.Id:D}/changes/{change.Id:D}/review", _productReviewAttempt.Value.Request))
        {
            _productReviewAttempt = null;
            await LoadProductChangesAsync(0);

            if (_productChangeTarget is { } current)
            {
                ResetProductTerms(current);
            }
        }
    }

    private static string DescribeTerms(CatalogProductTerms terms)
    {
        var expiry = terms.AllowsUndatedLots ? "undated lots allowed" : "expiry required";
        var container = terms.SealedContainerUnits?.ToString() ?? "unspecified";
        var pack = terms.SupplyPackUnits?.ToString() ?? "partial packs allowed";
        var opened = terms.AllowsOpenedContainerReview ? "separate opened-container review allowed" : "opened-container use prohibited";
        return $"{terms.Name} · {terms.Source} / {terms.SourceVersion} · {terms.PermittedUse} · {expiry} · sealed container {container} · supply pack {pack} · {opened}";
    }

    private void CloseProductChanges()
    {
        _productChangeTarget = null;
        _productChangeAttempt = null;
        _productReviewAttempt = null;
        _productReview = null;
        _productChanges = [];
        _productChangeAction = "Revise";
        _productChangeReason = _productReviewEvidence = "";
        _moreProductChanges = false;
        _productChangePage = 0;
    }
}
