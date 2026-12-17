using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Application.Features.Accounting.Ledger;

internal sealed partial class AccountingLedgerHandler
{
    public async Task<AppResponse<IReadOnlyList<PeriodResponse>>> Handle(GetPeriodsQuery request, CancellationToken ct)
    {
        IReadOnlyList<PeriodResponse> rows = await unit.Periods.ListAsync(query => query.Where(period => period.BookId == request.BookId)
            .OrderByDescending(period => period.Year).ThenBy(period => period.Number)
            .Select(period => new PeriodResponse(period.Id, period.Year, period.Number, period.StartDate, period.EndDate,
                period.Status.ToString(), period.ClosedAt, period.ClosedBy, period.ReopenedAt, period.ReopenReason)), ct).ConfigureAwait(false);
        return AppResponses.Success(rows);
    }

    public Task<AppResponse<Guid>> Handle(OpenFiscalYearCommand request, CancellationToken ct)
    {
        return WriteAsync(request.BookId, async () =>
        {
            if (await BookAsync(request.BookId, ct).ConfigureAwait(false) is null)
            {
                return Fail("Choose an existing set of books.");
            }

            var years = await unit.FiscalYears.ListAsync(query => query.Where(year => year.BookId == request.BookId).Select(year => year.Year), ct)
                .ConfigureAwait(false);
            var year = request.Request.Year;

            if (years.Contains(year))
            {
                return Fail($"Fiscal year {year} is already open.");
            }

            if (years.Count > 0 && year != years.Max() + 1 && year != years.Min() - 1)
            {
                return Fail("Fiscal years must be consecutive. Open the year next to an existing one.");
            }

            if (await unit.FiscalYears.AnyAsync(item => item.BookId == request.BookId && item.Year > year && item.ClosedAt != null, ct)
                .ConfigureAwait(false))
            {
                return Fail("A later fiscal year is already closed, so an earlier one cannot open.");
            }

            var created = await AddFiscalYearAsync(request.BookId, year, ct).ConfigureAwait(false);
            return await SaveAsync(created.Id, ct).ConfigureAwait(false);
        }, ct);
    }

    public async Task<AppResponse<Guid>> Handle(ClosePeriodCommand request, CancellationToken ct)
    {
        var current = await unit.Periods.FirstOrDefaultAsync(period => period.Id == request.Id, ct).ConfigureAwait(false);

        if (current is null)
        {
            return Fail("The period was not found.");
        }

        if (current.IsAdjustment)
        {
            return Fail("Period 13 closes with its fiscal year.");
        }

        return await WriteAsync(current.BookId, async () =>
        {
            var book = await BookAsync(current.BookId, ct).ConfigureAwait(false);
            var period = await unit.Periods.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (period is null || !period.IsOpen)
            {
                return Fail("Only an open period can close.");
            }

            var checks = await CloseChecksAsync(book!, period, ct).ConfigureAwait(false);

            if (checks.Refusal($"Period {period.Number} of {period.Year}", request.OverrideReason) is { } refusal)
            {
                return Fail(refusal);
            }

            period.Close(Actor, Now);
            await RecordAsync(period, PeriodEventKind.Closed, request.OverrideReason, checks, ct).ConfigureAwait(false);
            return await SaveAsync(period.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(ReopenPeriodCommand request, CancellationToken ct)
    {
        var current = await unit.Periods.FirstOrDefaultAsync(period => period.Id == request.Id, ct).ConfigureAwait(false);

        if (current is null)
        {
            return Fail("The period was not found.");
        }

        return await WriteAsync(current.BookId, async () =>
        {
            var period = await unit.Periods.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (period is { Status: PeriodStatus.Locked })
            {
                return Fail($"Fiscal year {period.Year} is closed, so its periods stay locked. Correct it with a journal in an open period.");
            }

            if (period is null || !period.Reopen(Actor, request.Request.Reason, Now))
            {
                return Fail("Only a closed period can reopen, and it needs a reason.");
            }

            await RecordAsync(period, PeriodEventKind.Reopened, request.Request.Reason, null, ct).ConfigureAwait(false);
            return await SaveAsync(period.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }
}
