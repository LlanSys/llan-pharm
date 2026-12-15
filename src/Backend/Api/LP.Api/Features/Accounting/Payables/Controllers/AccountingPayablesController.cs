using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Accounting.Payables;
using LP.SharedKernel.Features.Accounting.Payables.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Accounting.Payables.Controllers;

/// <summary>
/// Payables: supplier accounts, expense invoices and credit notes, supplier payments and allocations, with aged payables, supplier
/// statements and the reconciliation to the payables control accounts. One person prepares and another posts.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(131072)]
public sealed class AccountingPayablesController(ISender sender) : BaseController
{
    [HttpGet("books/{bookId:guid}/suppliers")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Suppliers(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSuppliersQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("suppliers")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> CreateSupplier(CreateSupplierRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateSupplierCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("suppliers/{id:guid}")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> UpdateSupplier(Guid id, UpdateSupplierRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateSupplierCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("suppliers/{id:guid}/statement")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Statement(Guid id, [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSupplierStatementQuery(id, from, to), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/supplier-documents")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> SupplierDocuments(Guid bookId, [FromQuery] Guid? supplierId, [FromQuery] string? kind, [FromQuery] string? status,
        CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSupplierDocumentsQuery(bookId, supplierId, kind, status), ct).ConfigureAwait(false));
    }

    [HttpGet("supplier-documents/{id:guid}")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> SupplierDocument(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSupplierDocumentQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-invoices")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> CreateSupplierInvoice(CreateSupplierInvoiceRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateSupplierInvoiceCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-credit-notes")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> CreateSupplierCreditNote(CreateSupplierCreditNoteRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateSupplierCreditNoteCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-documents/{id:guid}/post")]
    [RequirePermission("accounting.post_payables")]
    public async Task<IActionResult> PostSupplierDocument(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostSupplierDocumentCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-documents/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> DiscardSupplierDocument(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardSupplierDocumentCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/supplier-payments")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> SupplierPayments(Guid bookId, [FromQuery] Guid? supplierId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSupplierPaymentsQuery(bookId, supplierId), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-payments")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> CreateSupplierPayment(CreateSupplierPaymentRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateSupplierPaymentCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-payments/{id:guid}/post")]
    [RequirePermission("accounting.post_payables")]
    public async Task<IActionResult> PostSupplierPayment(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostSupplierPaymentCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-payments/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> DiscardSupplierPayment(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardSupplierPaymentCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("supplier-allocations")]
    [RequirePermission("accounting.prepare_payables")]
    public async Task<IActionResult> AllocateSupplierCredit(AllocateSupplierCreditRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AllocateSupplierCreditCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/aged-payables")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> AgedPayables(Guid bookId, [FromQuery] DateOnly asAt, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAgedPayablesQuery(bookId, asAt), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/payables-reconciliation")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> PayablesReconciliation(Guid bookId, [FromQuery] DateOnly asAt, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetPayablesReconciliationQuery(bookId, asAt), ct).ConfigureAwait(false));
    }
}
