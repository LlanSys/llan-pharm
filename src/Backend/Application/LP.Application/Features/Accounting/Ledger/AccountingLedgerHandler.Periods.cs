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

        return await WriteAsync(current.BookId, async () =>
        {
            var period = await unit.Periods.FindByIdAsync(request.Id, ct).ConfigureAwait(false);

            if (period is null || !period.Close(Actor, Now))
            {
                return Fail("Only an open period can close.");
            }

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

            if (period is null || !period.Reopen(Actor, request.Request.Reason, Now))
            {
                return Fail("Only a closed period can reopen, and it needs a reason.");
            }

            return await SaveAsync(period.Id, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }
}
