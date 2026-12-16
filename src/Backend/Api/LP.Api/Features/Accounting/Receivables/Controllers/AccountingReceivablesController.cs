using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Accounting.Receivables;
using LP.SharedKernel.Features.Accounting.Receivables.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Accounting.Receivables.Controllers;

/// <summary>
/// Receivables: customer and scheme accounts, the invoices and credit notes sales issue, receipts, deposits and refunds, allocations
/// and reports, and the queue of sales and settlements on their way into the ledger. Sales and settlements themselves arrive through
/// the in-process posting contract, never through this API.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(65536)]
public sealed class AccountingReceivablesController(ISender sender) : BaseController
{
    [HttpGet("books/{bookId:guid}/customers")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Customers(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCustomersQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("customers")]
    [RequirePermission("accounting.prepare_receivables")]
    public async Task<IActionResult> CreateCustomer(CreateCustomerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateCustomerCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("customers/{id:guid}")]
    [RequirePermission("accounting.prepare_receivables")]
    public async Task<IActionResult> UpdateCustomer(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateCustomerCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("customers/{id:guid}/statement")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Statement(Guid id, [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCustomerStatementQuery(id, from, to), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/customer-documents")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> CustomerDocuments(Guid bookId, [FromQuery] Guid? customerId, [FromQuery] string? kind,
        [FromQuery] bool openOnly, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCustomerDocumentsQuery(bookId, customerId, kind, openOnly), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/customer-receipts")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> CustomerReceipts(Guid bookId, [FromQuery] Guid? customerId, [FromQuery] string? status, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCustomerReceiptsQuery(bookId, customerId, status), ct).ConfigureAwait(false));
    }

    [HttpPost("customer-receipts")]
    [RequirePermission("accounting.prepare_receivables")]
    public async Task<IActionResult> CreateCustomerReceipt(CreateCustomerReceiptRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateCustomerReceiptCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("customer-receipts/{id:guid}/post")]
    [RequirePermission("accounting.post_receivables")]
    public async Task<IActionResult> PostCustomerReceipt(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostCustomerReceiptCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("customer-receipts/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_receivables")]
    public async Task<IActionResult> DiscardCustomerReceipt(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardCustomerReceiptCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("customer-allocations")]
    [RequirePermission("accounting.prepare_receivables")]
    public async Task<IActionResult> AllocateCustomerCredit(AllocateCustomerCreditRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AllocateCustomerCreditCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/aged-receivables")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> AgedReceivables(Guid bookId, [FromQuery] DateOnly asAt, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAgedReceivablesQuery(bookId, asAt), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/receivables-reconciliation")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> ReceivablesReconciliation(Guid bookId, [FromQuery] DateOnly asAt, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetReceivablesReconciliationQuery(bookId, asAt), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/source-postings")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> SourcePostings(Guid bookId, [FromQuery] string? status, [FromQuery] int page, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetSourcePostingsQuery(bookId, status ?? SourcePostingStatuses.Open, page), ct)
            .ConfigureAwait(false));
    }

    [HttpPost("source-postings/process")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> Process(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ProcessSourcePostingsCommand(), ct).ConfigureAwait(false));
    }
}
