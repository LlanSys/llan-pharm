using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Api.Features.Accounting.Cash.Dtos;
using LP.Application.Features.Accounting.Cash;
using LP.SharedKernel.Features.Accounting.Cash.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LP.Api.Features.Accounting.Cash.Controllers;

/// <summary>
/// Cash and bank: registered bank, M-Pesa and branch cash accounts, receipts, payments and transfers, statement import, matching
/// and the bank reconciliation. One person prepares a transaction and another posts it.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(131072)]
public sealed class AccountingCashController(ISender sender) : BaseController
{
    [HttpGet("books/{bookId:guid}/cash-accounts")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> CashAccounts(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCashAccountsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("cash-accounts")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> CreateCashAccount(CreateCashAccountRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateCashAccountCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("cash-accounts/{id:guid}")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> UpdateCashAccount(Guid id, UpdateCashAccountRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateCashAccountCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("cash-accounts/{id:guid}/statements")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Statements(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBankStatementsQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("cash-accounts/{id:guid}/statements")]
    [RequirePermission("accounting.prepare_cash"), EnableRateLimiting("FileUploadPolicy")]
    [RequestSizeLimit(ImportBankStatementCommand.MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImportBankStatementCommand.MaxRequestBytes, ValueCountLimit = 8)]
    public async Task<IActionResult> ImportStatement(Guid id, [FromForm] BankStatementUploadForm form, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);
        using var stream = form.File.OpenReadStream();
        var command = new ImportBankStatementCommand(id, Path.GetFileName(form.File.FileName), form.FromDate, form.ToDate, form.OpeningBalance,
            form.ClosingBalance, form.File.Length, stream);

        return HandleResponse(await sender.Send(command, ct).ConfigureAwait(false));
    }

    [HttpPost("bank-statements/{id:guid}/void")]
    [RequirePermission("accounting.prepare_cash")]
    public async Task<IActionResult> VoidStatement(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new VoidBankStatementCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("cash-accounts/{id:guid}/matching")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Matching(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCashMatchingQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("cash-accounts/{id:guid}/matches")]
    [RequirePermission("accounting.prepare_cash")]
    public async Task<IActionResult> CreateMatches(Guid id, CreateBankMatchesRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateBankMatchesCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("bank-matches/{id:guid}/undo")]
    [RequirePermission("accounting.prepare_cash")]
    public async Task<IActionResult> UndoMatch(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UndoBankMatchCommand(id), ct).ConfigureAwait(false));
    }

    [HttpGet("cash-accounts/{id:guid}/reconciliation")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Reconciliation(Guid id, [FromQuery] DateOnly asAt, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCashReconciliationQuery(id, asAt), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/cash-transactions")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> CashTransactions(Guid bookId, [FromQuery] Guid? cashAccountId, [FromQuery] string? status, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCashTransactionsQuery(bookId, cashAccountId, status), ct).ConfigureAwait(false));
    }

    [HttpPost("cash-transactions")]
    [RequirePermission("accounting.prepare_cash")]
    public async Task<IActionResult> CreateCashTransaction(CreateCashTransactionRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateCashTransactionCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("cash-transactions/{id:guid}/post")]
    [RequirePermission("accounting.post_cash")]
    public async Task<IActionResult> PostCashTransaction(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostCashTransactionCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("cash-transactions/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_cash")]
    public async Task<IActionResult> DiscardCashTransaction(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardCashTransactionCommand(id), ct).ConfigureAwait(false));
    }
}
