using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Operations.StockFoundation;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Operations.StockFoundation.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/operations/stock")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("core")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(262144)]
public sealed partial class StockFoundationController(ISender sender) : BaseController
{
    [HttpPost("owners")]
    [RequirePermission("branches.manage")]
    public async Task<IActionResult> CreateLegalOwner(CreateLegalOwnerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateLegalOwnerCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("branches/{id:guid}/owner")]
    [RequirePermission("branches.manage")]
    public async Task<IActionResult> BindBranchOwner(Guid id, BindBranchOwnerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new BindBranchOwnerCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("ingredients")]
    [RequirePermission("catalog.manage")]
    public async Task<IActionResult> CreateIngredient(CreateIngredientRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateIngredientCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("formulations")]
    [RequirePermission("catalog.manage")]
    public async Task<IActionResult> CreateFormulation(CreateFormulationRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateFormulationCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("formulations/{id:guid}/verify")]
    [RequirePermission("catalog.approve")]
    public async Task<IActionResult> VerifyFormulation(Guid id, ApprovalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new VerifyFormulationCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("products")]
    [RequirePermission("catalog.manage")]
    public async Task<IActionResult> CreateProduct(CreateProductRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateProductCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("products/{id:guid}/approve")]
    [RequirePermission("catalog.approve")]
    public async Task<IActionResult> ApproveProduct(Guid id, ApprovalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveProductCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("products/{id:guid}/changes"), RequirePermission("catalog.manage")]
    public async Task<IActionResult> ProposeProductChange(Guid id, ProposeCatalogProductChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ProposeCatalogProductChangeCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("products/{id:guid}/changes/{changeId:guid}/review"), RequirePermission("catalog.approve")]
    public async Task<IActionResult> ReviewProductChange(Guid id, Guid changeId, ReviewCatalogProductChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReviewCatalogProductChangeCommand(id, changeId, request), ct).ConfigureAwait(false));
    }

    [HttpGet("products/{id:guid}/changes"), RequirePermission("catalog.view")]
    public async Task<IActionResult> ProductChanges(Guid id, CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetCatalogProductChangesQuery(id, page), ct).ConfigureAwait(false));
    }

    [HttpPost("packs")]
    [RequirePermission("catalog.approve")]
    public async Task<IActionResult> CreatePack(CreatePackRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreatePackCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("packs/{id:guid}/changes"), RequirePermission("catalog.manage")]
    public async Task<IActionResult> ProposePackChange(Guid id, ProposeProductPackChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ProposeProductPackChangeCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("packs/{id:guid}/changes/{changeId:guid}/review"), RequirePermission("catalog.approve")]
    public async Task<IActionResult> ReviewPackChange(Guid id, Guid changeId, ReviewProductPackChangeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReviewProductPackChangeCommand(id, changeId, request), ct).ConfigureAwait(false));
    }

    [HttpGet("packs/{id:guid}/changes"), RequirePermission("catalog.view")]
    public async Task<IActionResult> PackChanges(Guid id, CancellationToken ct, int page = 0)
    {
        return HandleResponse(await sender.Send(new GetProductPackChangesQuery(id, page), ct).ConfigureAwait(false));
    }

    [HttpPost("locations")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> CreateLocation(CreateLocationRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateLocationCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("batches")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> CreateBatch(CreateBatchRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateBatchCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("batches/{id:guid}/restriction")]
    [RequirePermission("stock.approve")]
    public async Task<IActionResult> RestrictBatch(Guid id, BatchRestrictionRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RestrictBatchCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("batches/{id:guid}/recall"), RequirePermission("stock.approve")]
    public async Task<IActionResult> RecallBatch(Guid id, RecallBatchRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RecallBatchCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("documents")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> CreateStockDocument(CreateStockDocumentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateStockDocumentCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("documents/{id:guid}/post")]
    [RequirePermission("stock.approve")]
    public async Task<IActionResult> PostStockDocument(Guid id, ApprovalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostStockDocumentCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers")]
    [RequirePermission("stock.transfer")]
    public async Task<IActionResult> CreateStockTransfer(CreateStockTransferRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateStockTransferCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/approve")]
    [RequirePermission("stock.approve")]
    public async Task<IActionResult> ApproveStockTransfer(Guid id, ApprovalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApproveStockTransferCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/receive")]
    [RequirePermission("stock.transfer")]
    public async Task<IActionResult> ReceiveStockTransfer(Guid id, ReceiveStockTransferRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReceiveStockTransferCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("owners")]
    [RequirePermission("branches.view")]
    public async Task<IActionResult> GetLegalOwners(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetLegalOwnersQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("branches")]
    [RequirePermission("branches.view")]
    public async Task<IActionResult> GetOwnedBranches(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetOwnedBranchesQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("ingredients")]
    [RequirePermission("catalog.view")]
    public async Task<IActionResult> GetIngredients(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetIngredientsQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("formulations")]
    [RequirePermission("catalog.view")]
    public async Task<IActionResult> GetFormulations(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetFormulationsQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("products")]
    [RequirePermission("catalog.view")]
    public async Task<IActionResult> GetProducts(string search = "", int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetProductsQuery(search, page), ct).ConfigureAwait(false));
    }

    [HttpGet("packs")]
    [RequirePermission("catalog.view")]
    public async Task<IActionResult> GetPacks(Guid? productId = null, int page = 0, bool includeEnded = false, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetPacksQuery(productId, page, includeEnded), ct).ConfigureAwait(false));
    }

    [HttpGet("locations")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetLocations(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetLocationsQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("batches")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetBatches(Guid? productId = null, int page = 0, Guid? legalOwnerId = null, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetBatchesQuery(productId, page, legalOwnerId), ct).ConfigureAwait(false));
    }

    [HttpGet("documents")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetStockDocuments(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetStockDocumentsQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("transfers")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetStockTransfers(int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetStockTransfersQuery(page), ct).ConfigureAwait(false));
    }

    [HttpGet("balances")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetStockBalances(Guid? locationId = null, bool eligibleOnly = false, int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetStockBalancesQuery(locationId, eligibleOnly, page), ct).ConfigureAwait(false));
    }

    [HttpGet("movements")]
    [RequirePermission("stock.view")]
    public async Task<IActionResult> GetStockMovements(Guid? locationId = null, int page = 0, CancellationToken ct = default)
    {
        return HandleResponse(await sender.Send(new GetStockMovementsQuery(locationId, page), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/issue")]
    [RequirePermission("stock.transfer")]
    public async Task<IActionResult> IssueTransfer(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new IssueStockTransferCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("barcode")]
    [RequirePermission("catalog.view")]
    public async Task<IActionResult> Barcode(string code, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new FindPackQuery(code), ct).ConfigureAwait(false));
    }

    [HttpPost("documents/{id:guid}/reject")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> RejectDocument(Guid id, RejectStockWorkRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RejectStockWorkCommand(id, false, request), ct).ConfigureAwait(false));
    }

    [HttpPost("transfers/{id:guid}/cancel")]
    [RequirePermission("stock.transfer")]
    public async Task<IActionResult> CancelTransfer(Guid id, RejectStockWorkRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new RejectStockWorkCommand(id, true, request), ct).ConfigureAwait(false));
    }

    [HttpPost("opening-import/preview")]
    [RequirePermission("stock.manage")]
    public async Task<IActionResult> PreviewOpeningImport(PreviewOpeningImportRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PreviewOpeningImportCommand(request), ct).ConfigureAwait(false));
    }
}
