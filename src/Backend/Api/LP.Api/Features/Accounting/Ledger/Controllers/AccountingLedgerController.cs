using Asp.Versioning;
using LP.Api.Common.Authorization;
using LP.Api.Common.Controllers;
using LP.Application.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Api.Features.Accounting.Ledger.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/accounting")]
[Authorize(Policy = "ChainAdministration")]
[RequireModule("accounting", "/accounting")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(262144)]
public sealed class AccountingLedgerController(ISender sender) : BaseController
{
    [HttpGet("legal-owners")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> LegalOwners(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetLegalOwnerOptionsQuery(), ct).ConfigureAwait(false));
    }

    [HttpGet("books")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Books(CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBooksQuery(), ct).ConfigureAwait(false));
    }

    [HttpPost("books")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> CreateBook(CreateBookRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateBookCommand(request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/branches")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Branches(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBranchOptionsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/accounts")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Accounts(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAccountsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("accounts")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> CreateAccount(CreateAccountRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateAccountCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("accounts/{id:guid}")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> UpdateAccount(Guid id, UpdateAccountRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateAccountCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("accounts/{id:guid}/ledger")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> AccountLedger(Guid id, [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetAccountLedgerQuery(id, from, to, branchId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/posting-roles")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> PostingRoles(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetPostingRolesQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPut("books/{bookId:guid}/posting-roles")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> SetPostingRole(Guid bookId, SetPostingRoleRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new SetPostingRoleCommand(bookId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/posting-roles/complete")]
    [RequirePermission("accounting.configure")]
    public async Task<IActionResult> CompletePostingRoles(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CompletePostingRolesCommand(bookId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/periods")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Periods(Guid bookId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetPeriodsQuery(bookId), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/fiscal-years")]
    [RequirePermission("accounting.manage_periods")]
    public async Task<IActionResult> OpenFiscalYear(Guid bookId, OpenFiscalYearRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new OpenFiscalYearCommand(bookId, request), ct).ConfigureAwait(false));
    }

    [HttpPost("periods/{id:guid}/close")]
    [RequirePermission("accounting.manage_periods")]
    public async Task<IActionResult> ClosePeriod(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ClosePeriodCommand(id), ct).ConfigureAwait(false));
    }

    /// <summary>Closes a period although checks failed. Whoever holds this permission answers for the recorded reason.</summary>
    [HttpPost("periods/{id:guid}/close-override")]
    [RequirePermission("accounting.manage_periods")]
    [RequirePermission("accounting.override_close")]
    public async Task<IActionResult> OverrideClosePeriod(Guid id, CloseOverrideRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ClosePeriodCommand(id, request.Reason ?? ""), ct).ConfigureAwait(false));
    }

    [HttpGet("periods/{id:guid}/close-checklist")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> CloseChecklist(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetCloseChecklistQuery(id), ct).ConfigureAwait(false));
    }

    [HttpGet("periods/{id:guid}/history")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> PeriodHistory(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetPeriodHistoryQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/fiscal-years/{year:int}/close")]
    [RequirePermission("accounting.close_year")]
    public async Task<IActionResult> CloseFiscalYear(Guid bookId, int year, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CloseFiscalYearCommand(bookId, year), ct).ConfigureAwait(false));
    }

    [HttpPost("books/{bookId:guid}/fiscal-years/{year:int}/close-override")]
    [RequirePermission("accounting.close_year")]
    [RequirePermission("accounting.override_close")]
    public async Task<IActionResult> OverrideCloseFiscalYear(Guid bookId, int year, CloseOverrideRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CloseFiscalYearCommand(bookId, year, request.Reason ?? ""), ct).ConfigureAwait(false));
    }

    [HttpPost("periods/{id:guid}/reopen")]
    [RequirePermission("accounting.manage_periods")]
    public async Task<IActionResult> ReopenPeriod(Guid id, ReopenPeriodRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReopenPeriodCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/journals")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Journals(Guid bookId, [FromQuery] string? status, [FromQuery] int page, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetJournalsQuery(bookId, status, page), ct).ConfigureAwait(false));
    }

    [HttpGet("journals/{id:guid}")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> Journal(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetJournalQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost("journals")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> CreateJournal(CreateJournalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateJournalCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("journals/{id:guid}/post")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> PostJournal(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new PostJournalCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("journals/{id:guid}/discard")]
    [RequirePermission("accounting.prepare_journals")]
    public async Task<IActionResult> DiscardJournal(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new DiscardJournalCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("journals/{id:guid}/reverse")]
    [RequirePermission("accounting.post_journals")]
    public async Task<IActionResult> ReverseJournal(Guid id, ReverseJournalRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ReverseJournalCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/trial-balance")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> TrialBalance(Guid bookId, [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? branchId,
        [FromQuery] bool beforeClose, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetTrialBalanceQuery(bookId, from, to, branchId, beforeClose), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/profit-and-loss")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> ProfitAndLoss(Guid bookId, [FromQuery] int year, [FromQuery] int period, [FromQuery] Guid? branchId,
        CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetProfitAndLossQuery(bookId, year, period, branchId), ct).ConfigureAwait(false));
    }

    [HttpGet("books/{bookId:guid}/balance-sheet")]
    [RequirePermission("accounting.view")]
    public async Task<IActionResult> BalanceSheet(Guid bookId, [FromQuery] DateOnly asAt, [FromQuery] Guid? branchId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetBalanceSheetQuery(bookId, asAt, branchId), ct).ConfigureAwait(false));
    }
}
