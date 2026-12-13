using LP.Domain.Features.Accounting.Ledger;
using LP.Domain.Features.Accounting.Ledger.Entities;
using LP.Domain.Features.Accounting.Ledger.Enums;

namespace LP.Tests.Unit.Domain.Accounting;

public sealed class LedgerInvariantTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Book = Guid.CreateVersion7();
    private static readonly Guid Cash = Guid.CreateVersion7();
    private static readonly Guid Rent = Guid.CreateVersion7();

    [Fact]
    public void FiscalYearHasTwelveCalendarMonthsAndAnAdjustmentPeriod()
    {
        var periods = new FiscalYear(Book, 2028, "setup").CreatePeriods("setup");

        Assert.Equal(13, periods.Count);
        Assert.Equal(new DateOnly(2028, 2, 29), periods[1].EndDate);
        Assert.True(periods[12].IsAdjustment);
        Assert.Equal(new DateOnly(2028, 12, 31), periods[12].StartDate);
        Assert.False(periods[12].Contains(new DateOnly(2028, 12, 31)));
        Assert.True(periods[11].Contains(new DateOnly(2028, 12, 31)));
    }

    [Fact]
    public void JournalMustBalanceWithOneSidedTwoDecimalLines()
    {
        var journal = Draft();
        Assert.Equal("A journal needs at least two lines.", journal.BalanceError());

        journal.AddLine(Rent, null, 10m, 0m, null);
        journal.AddLine(Cash, null, 0m, 9.99m, null);
        Assert.Equal("Total debits must equal total credits.", journal.BalanceError());

        var twoSided = Draft();
        twoSided.AddLine(Rent, null, 10m, 10m, null);
        twoSided.AddLine(Cash, null, 0m, 0m, null);
        Assert.NotNull(twoSided.BalanceError());

        var fractional = Draft();
        fractional.AddLine(Rent, null, 1.005m, 0m, null);
        fractional.AddLine(Cash, null, 0m, 1.005m, null);
        Assert.NotNull(fractional.BalanceError());

        var negative = Draft();
        negative.AddLine(Rent, null, -5m, 0m, null);
        negative.AddLine(Cash, null, 0m, -5m, null);
        Assert.NotNull(negative.BalanceError());
    }

    [Fact]
    public void PostedJournalIsFrozenAndOnlyPostsIntoAnOpenPeriodOfItsBook()
    {
        var period = Period();
        var unbalanced = Draft();
        unbalanced.AddLine(Rent, null, 10m, 0m, null);
        unbalanced.AddLine(Cash, null, 0m, 5m, null);
        Assert.Throws<InvalidOperationException>(() => unbalanced.Post(1, period, period.StartDate, false, "approver", Now));

        var closed = Period();
        Assert.True(closed.Close("approver", Now));
        Assert.Throws<InvalidOperationException>(() => Balanced().Post(1, closed, closed.StartDate, false, "approver", Now));

        var foreign = new FiscalYear(Guid.CreateVersion7(), 2026, "setup").CreatePeriods("setup")[0];
        Assert.Throws<InvalidOperationException>(() => Balanced().Post(1, foreign, foreign.StartDate, false, "approver", Now));

        var journal = Balanced();
        journal.Post(7, period, period.StartDate, false, "approver", Now);
        Assert.Equal(JournalStatus.Posted, journal.Status);
        Assert.Equal(7, journal.Number);
        Assert.Throws<InvalidOperationException>(() => journal.AddLine(Rent, null, 1m, 0m, null));
        Assert.Throws<InvalidOperationException>(() => journal.Post(8, period, period.StartDate, false, "approver", Now));
        Assert.False(journal.Discard("preparer", Now));
    }

    [Fact]
    public void ReversalSwapsEveryLineAndCanHappenOnlyOnce()
    {
        var period = Period();
        var journal = Balanced();
        Assert.Throws<InvalidOperationException>(() => journal.CreateReversal(new DateOnly(2026, 3, 2), "Too early", "approver"));
        journal.Post(1, period, period.StartDate, false, "approver", Now);

        var reversal = journal.CreateReversal(new DateOnly(2026, 3, 2), "Wrong branch", "approver");
        Assert.Equal(JournalSources.Reversal, reversal.SourceKind);
        Assert.Equal(journal.Id, reversal.ReversalOfId);
        Assert.Null(reversal.BalanceError());
        Assert.All(reversal.Lines, line =>
        {
            var original = journal.Lines.Single(item => item.LineNumber == line.LineNumber);
            Assert.Equal(original.Debit, line.Credit);
            Assert.Equal(original.Credit, line.Debit);
            Assert.Equal(original.AccountId, line.AccountId);
        });

        journal.MarkReversed(reversal.Id, "approver", Now);
        Assert.Throws<InvalidOperationException>(() => journal.CreateReversal(new DateOnly(2026, 3, 3), "Again", "approver"));
        reversal.Post(2, period, period.StartDate, false, "approver", Now);
        Assert.Throws<InvalidOperationException>(() => reversal.CreateReversal(new DateOnly(2026, 3, 3), "Reverse the reversal", "approver"));
    }

    [Fact]
    public void ClosedPeriodReopensOnlyWithAReason()
    {
        var period = Period();
        Assert.False(period.Reopen("approver", "Not closed", Now));
        Assert.True(period.Close("approver", Now));
        Assert.False(period.Close("approver", Now));
        Assert.False(period.Reopen("approver", "   ", Now));
        Assert.True(period.Reopen("approver", " Late supplier credit ", Now));
        Assert.Equal("Late supplier credit", period.ReopenReason);
        Assert.True(period.IsOpen);
    }

    [Theory]
    [InlineData(AccountType.Asset, true, false)]
    [InlineData(AccountType.Expense, true, true)]
    [InlineData(AccountType.Liability, false, false)]
    [InlineData(AccountType.Equity, false, false)]
    [InlineData(AccountType.Income, false, true)]
    public void AccountTypesKnowTheirNormalSideAndStatement(AccountType type, bool debitNormal, bool profitAndLoss)
    {
        Assert.Equal(debitNormal, AccountTypeRules.IsDebitNormal(type));
        Assert.Equal(profitAndLoss, AccountTypeRules.IsProfitAndLoss(type));
    }

    private static FiscalPeriod Period()
    {
        return new FiscalYear(Book, 2026, "setup").CreatePeriods("setup")[2];
    }

    private static Journal Draft()
    {
        return new Journal(Book, JournalSources.Manual, null, new DateOnly(2026, 3, 1), false, "Branch rent", "preparer");
    }

    private static Journal Balanced()
    {
        var journal = Draft();
        journal.AddLine(Rent, Guid.CreateVersion7(), 45_000m, 0m, null);
        journal.AddLine(Cash, null, 0m, 45_000m, null);
        return journal;
    }
}
