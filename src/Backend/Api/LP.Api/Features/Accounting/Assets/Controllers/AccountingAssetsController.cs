using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Accounting.Assets;
using LP.SharedKernel.Features.Accounting.Assets.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Accounting.Assets.Controllers;

/// <summary>
/// Fixed assets: categories, the register, monthly depreciation and disposals. A background job posts depreciation once a month has
/// ended; the run here posts what is due without waiting for it.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(65536)]
public sealed class AccountingAssetsController(ISender sender) : BaseController
{
    [HttpGet("books/{bookId:guid}/asset-categories")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Categories(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAssetCategoriesQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/asset-categories/template")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> ApplyCategoryTemplate(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApplyAssetCategoryTemplateCommand(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("asset-categories")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> CreateCategory(CreateAssetCategoryRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateAssetCategoryCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("asset-categories/{id:guid}")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> UpdateCategory(Guid id, UpdateAssetCategoryRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateAssetCategoryCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/fixed-assets")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Assets(Guid bookId, [FromQuery] string? status, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetFixedAssetsQuery(bookId, status), ct).ConfigureAwait(false));
    }

    [HttpPost("fixed-assets")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> CreateAsset(CreateFixedAssetRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateFixedAssetCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("fixed-assets/{id:guid}/charges")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Charges(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAssetChargesQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("fixed-assets/{id:guid}/approve")]
    [RequirePermission("accounting.post_assets")]
    public async Task<IActionResult> ApproveAsset(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveFixedAssetCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("fixed-assets/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> DiscardAsset(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardFixedAssetCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/depreciation")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Depreciation(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetDepreciationQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/depreciation/run")]
    [RequirePermission("accounting.post_assets")]
    public async Task<IActionResult> RunDepreciation(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RunDepreciationCommand(bookId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/asset-disposals")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Disposals(Guid bookId, [FromQuery] string? status, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAssetDisposalsQuery(bookId, status), ct).ConfigureAwait(false));
    }

    [HttpPost("asset-disposals")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> CreateDisposal(CreateAssetDisposalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateAssetDisposalCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("asset-disposals/{id:guid}/post")]
    [RequirePermission("accounting.post_assets")]
    public async Task<IActionResult> PostDisposal(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostAssetDisposalCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("asset-disposals/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_assets")]
    public async Task<IActionResult> DiscardDisposal(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardAssetDisposalCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/asset-reconciliation")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Reconciliation(Guid bookId, [FromQuery] DateOnly asAt, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAssetReconciliationQuery(bookId, asAt), ct).ConfigureAwait(false));
    }
}
