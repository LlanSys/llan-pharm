using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Accounting.Tax;
using LP.SharedKernel.Features.Accounting.Tax.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Accounting.Tax.Controllers;

/// <summary>
/// Tax codes and their dated rates, product tax classification with eTIMS item fields, tax quotes, the VAT summary per period,
/// and maker-checker VAT settlements and adjustments.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(65536)]
public sealed class AccountingTaxController(ISender sender) : BaseController
{
    [HttpGet("books/{bookId:guid}/tax-codes")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> TaxCodes(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetTaxCodesQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/tax-codes/kenya-template")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> ApplyKenyaTemplate(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ApplyKenyaTaxTemplateCommand(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("tax-codes")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> CreateTaxCode(CreateTaxCodeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateTaxCodeCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("tax-codes/{id:guid}")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> UpdateTaxCode(Guid id, UpdateTaxCodeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateTaxCodeCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("tax-codes/{id:guid}/rates")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> AddTaxRate(Guid id, AddTaxRateRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AddTaxRateCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("tax-codes/{id:guid}/confirm-kra")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> ConfirmKraMapping(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ConfirmKraMappingCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/product-tax")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> ProductTax(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetProductTaxQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("product-tax")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> SetProductTax(SetProductTaxRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SetProductTaxCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/tax-quote")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> TaxQuote(Guid bookId, [FromQuery] Guid? productId, [FromQuery] Guid? taxCodeId, [FromQuery] DateOnly date,
        [FromQuery] decimal amount, [FromQuery] string? direction, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetTaxQuoteQuery(bookId, productId, taxCodeId, date, amount, direction ?? TaxValues.Output), ct)
            .ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/vat-summary")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> VatSummary(Guid bookId, [FromQuery] Guid periodId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetVatSummaryQuery(bookId, periodId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/vat-settlements")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> VatSettlements(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetVatSettlementsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("vat-settlements")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> PrepareVatSettlement(PrepareVatSettlementRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PrepareVatSettlementCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("vat-settlements/{id:guid}/post")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> PostVatSettlement(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostVatSettlementCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("vat-settlements/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> DiscardVatSettlement(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardVatSettlementCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/vat-adjustments")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> VatAdjustments(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetVatAdjustmentsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("vat-adjustments")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> CreateVatAdjustment(CreateVatAdjustmentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateVatAdjustmentCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("vat-adjustments/{id:guid}/post")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> PostVatAdjustment(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostVatAdjustmentCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("vat-adjustments/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> DiscardVatAdjustment(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardVatAdjustmentCommand(id), ct).ConfigureAwait(false));
    }
}
