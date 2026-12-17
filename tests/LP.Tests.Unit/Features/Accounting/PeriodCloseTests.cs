using LP.Application.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.SharedKernel.Features.Accounting.Ledger;
using LP.SharedKernel.Features.Accounting.Ledger.Dtos;

namespace LP.Tests.Unit.Features.Accounting;

public sealed class PeriodCloseTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AReasonOverridesOnlyChecksThatMayBeOverridden()
    {
        var checks = new CloseChecks();
        checks.Require("Passed", null, "Fine.");
        checks.Advise("Nothing to say", null);
        checks.Advise("Note", "Worth a look.");
        Assert.True(checks.IsReady);
        Assert.Null(checks.Refusal("The period", null));
        Assert.Equal([CloseCheckStatuses.Passed, CloseCheckStatuses.Advice], checks.Items.Select(item => item.Status));

        checks.Require("Drafts", "Two drafts.", "None.");
        Assert.Contains("Two drafts.", checks.Refusal("The period", null), StringComparison.Ordinal);
        Assert.NotNull(checks.Refusal("The period", " "));
        Assert.Null(checks.Refusal("The period", "Agreed with the owner"));

        checks.Require("Ended", "Still running.", "Ended.", canOverride: false);
        Assert.False(checks.CanOverride);
        var refusal = checks.Refusal("The period", "Agreed with the owner");
        Assert.Contains("Still running.", refusal, StringComparison.Ordinal);
        Assert.DoesNotContain("Two drafts.", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void AClosedYearKeepsItsClosingJournalAndLockedPeriodsStayLocked()
    {
        var year = new FiscalYear(Guid.CreateVersion7(), 2026, "opener");
        Assert.False(year.IsClosed);
        var journal = Guid.CreateVersion7();
        year.Close(journal, "controller", Now);
        Assert.True(year.IsClosed);
        Assert.Equal((journal, "controller", Now), (year.ClosingJournalId, year.ClosedBy, year.ClosedAt));

        var period = year.CreatePeriods("opener")[0];
        period.Lock("controller", Now);
        Assert.Equal(PeriodStatus.Locked, period.Status);
        Assert.False(period.Reopen("controller", "Too late", Now));
        Assert.Equal(PeriodStatus.Locked, period.Status);
    }

    [Fact]
    public void ProfitFiguresAddAndSubtractColumnByColumn()
    {
        var figures = new ProfitFigures(1m, 2m, 3m, 4m);
        Assert.Equal(new ProfitFigures(2m, 4m, 6m, 8m), figures + figures);
        Assert.True((figures - figures).IsZero);
        Assert.Equal(new ProfitFigures(-1m, -2m, -3m, -4m), ProfitFigures.Zero - figures);
    }

    [Fact]
    public void CsvQuotesTextKeepsNumbersPlainAndDisarmsFormulas()
    {
        var csv = ReportCsv.Build(
        [
            ["Rent, \"main\" shop", -1234.5m, new DateOnly(2026, 3, 1), 7, null],
            ["=HYPERLINK(\"x\")", "+1", "-2", "@cmd", "\tx"],
            ["Two\nlines"]
        ]);

        Assert.Equal("\"Rent, \"\"main\"\" shop\",-1234.50,2026-03-01,7,\r\n\"'=HYPERLINK(\"\"x\"\")\",'+1,'-2,'@cmd,'\tx\r\n\"Two\nlines\"\r\n", csv);
    }
}
