using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using LP.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LP.UI.Blazor.Features.Operations.StockFoundation.Contracts.Interfaces;
using LP.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Components;

public partial class ProductPackChangesPanel
{
    [Inject] private IStockFoundationClient Api { get; set; } = null!;
    [Inject] private IAuthSession AuthSession { get; set; } = null!;
    [Parameter, EditorRequired] public PackResponse Pack { get; set; } = null!;
    [Parameter] public EventCallback OnPublished { get; set; }

    private readonly CancellationTokenSource _lifetime = new();
    private IReadOnlyList<ProductPackChangeResponse> _changes = [];
    private ProposeProductPackChangeRequest? _proposalAttempt;
    private (Guid Target, ReviewProductPackChangeRequest Request)? _reviewAttempt;
    private ProductPackChangeResponse? _review;
    private string _action = "Revise", _name = "", _reason = "", _reviewEvidence = "";
    private string? _message;
    private long _units;
    private int _page;
    private bool _hasMore, _busy, _error, _closed;

    private string Endpoint => $"packs/{Pack.Id:D}/changes";
    private bool CanPropose => !_closed && !Pack.EndedAt.HasValue && AuthSession.HasPermission("catalog.manage");

    protected override Task OnInitializedAsync()
    {
        _name = Pack.Name;
        _units = Pack.UnitsPerPack;
        return LoadPageAsync(0);
    }

    private Task LoadPageAsync(int page)
    {
        return RunAsync(ct => RefreshAsync(page, ct));
    }

    private async Task RefreshAsync(int page, CancellationToken ct)
    {
        _review = null;
        var response = await Api.ListAsync<ProductPackChangeResponse>(Endpoint, $"?page={page}", ct);

        if (Accept(response) && response.Data is { } result)
        {
            _changes = result.Items;
            _page = page;
            _hasMore = result.HasMore;
            _closed |= _changes.Any(x => x.PackId == Pack.Id && x.PackEndedAt.HasValue);
        }
    }

    private Task ProposeAsync()
    {
        return RunAsync(async ct =>
        {
            if (!CanPropose)
            {
                return;
            }

            var revise = _action == "Revise";
            var draft = new ProposeProductPackChangeRequest(Guid.Empty, _action, revise ? _name.Trim() : null,
                revise ? _units : null, _reason.Trim());

            if (_proposalAttempt is null || (_proposalAttempt with { OperationId = Guid.Empty }) != draft)
            {
                _proposalAttempt = draft with { OperationId = Guid.CreateVersion7() };
            }

            if (Accept(await Api.WriteAsync(Endpoint, _proposalAttempt, ct)))
            {
                _proposalAttempt = null;
                _reason = "";
                await RefreshAsync(0, ct);

                if (!_error)
                {
                    _message = "Pack change submitted for independent review.";
                }
            }
        });
    }

    private bool CanReview(ProductPackChangeResponse change)
    {
        return change.Approved is null && change.PreparedBy != AuthSession.CurrentUser?.AppUserId
            && AuthSession.HasPermission("catalog.approve");
    }

    private void SelectReview(ProductPackChangeResponse change)
    {
        _review = change;
        _reviewEvidence = "";
    }

    private Task ReviewAsync(bool approve)
    {
        return RunAsync(async ct =>
        {
            if (_review is not { } change || !CanReview(change) || (approve && change.PackEndedAt.HasValue))
            {
                return;
            }

            var draft = new ReviewProductPackChangeRequest(Guid.Empty, approve, _reviewEvidence.Trim());

            if (_reviewAttempt is not { } prior || prior.Target != change.Id || (prior.Request with { OperationId = Guid.Empty }) != draft)
            {
                _reviewAttempt = (change.Id, draft with { OperationId = Guid.CreateVersion7() });
            }

            var saved = await Api.WriteAsync($"packs/{change.PackId:D}/changes/{change.Id:D}/review", _reviewAttempt.Value.Request, ct);

            if (Accept(saved))
            {
                _reviewAttempt = null;
                _reviewEvidence = "";
                _closed |= approve && Pack.Id == change.PackId;
                await RefreshAsync(0, ct);

                if (approve)
                {
                    await OnPublished.InvokeAsync();
                }

                if (!_error)
                {
                    _message = approve ? "Pack change approved." : "Pack change rejected.";
                }
            }
        });
    }

    private bool Accept<T>(AppResponse<T> response)
    {
        if (response.IsSuccess)
        {
            return true;
        }

        _error = true;
        _message = UserMessageSanitizer.Normalize(response.Message, "Could not complete this pack change.");
        return false;
    }

    private async Task RunAsync(Func<CancellationToken, Task> operation)
    {
        if (_busy || AuthSession.CurrentUser is not { HasMfaProof: true } || !AuthSession.HasPermission("catalog.view"))
        {
            return;
        }

        _busy = true;
        _error = false;
        _message = null;

        try
        {
            await operation(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The pack panel closed before the request completed.
        }
        finally
        {
            _busy = false;
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
