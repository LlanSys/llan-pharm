using LP.Domain.Features.Accounting.Cash;
using LP.Domain.Features.Accounting.Cash.Entities;
using LP.Domain.Features.Accounting.Cash.Enums;

namespace LP.Tests.Unit.Domain.Accounting;

public sealed class CashTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 31, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Book = Guid.CreateVersion7();
    private static readonly Guid Bank = Guid.CreateVersion7();
    private static readonly Guid Till = Guid.CreateVersion7();
    private static readonly DateOnly Date = new(2026, 3, 10);

    private static readonly StatementLayout BankLayout = new(",", "Date", "dd/MM/yyyy", "Details", "Ref", null, "Credit", "Debit", null, null);
    private static readonly StatementLayout SignedLayout = new(";", "Date", "yyyy-MM-dd", "Details", null, "Amount", null, null, null, null);
    private static readonly StatementLayout MpesaLayout = new(",", "Completion Time", "yyyy-MM-dd HH:mm:ss", "Details", "Receipt No.", null, "Paid In",
        "Withdrawn", "Transaction Status", "Completed");

    [Fact]
    public void ABankFileIsReadBelowItsTitleLinesWithQuotedTextAndThousands()
    {
        const string Csv = "﻿Synthetic Bank\r\nAccount,000\r\n\r\nDate,Ref,Details,Debit,Credit,Balance\r\n"
            + "10/03/2026,FT100,\"Deposit, branch A\",,\"12,500.50\",\"12,500.50\"\r\n"
            + "11/03/2026,CHQ 7,\"Said \"\"thanks\"\"\nsecond line\",\"1,000.00\",,\"11,500.50\"\r\n"
            + "12/03/2026,,No movement,0.00,0.00,\r\n"
            + ",,Closing balance,,,\"11,500.50\"\r\n";

        var file = StatementFile.Parse(Csv, BankLayout);

        Assert.Null(file.Error);
        Assert.Equal([new StatementFileRow(new DateOnly(2026, 3, 10), "Deposit, branch A", "FT100", 12_500.50m),
            new StatementFileRow(new DateOnly(2026, 3, 11), "Said \"thanks\"\nsecond line", "CHQ 7", -1_000m)], file.Rows);

        Assert.Equal(2, file.Skipped);
    }

    [Fact]
    public void AnMpesaFileKeepsOnlyCompletedRowsAndReadsWithdrawalsAsMoneyOut()
    {
        const string Csv = "Receipt No.,Completion Time,Details,Transaction Status,Paid In,Withdrawn\n"
            + "SCA1B2C3D4,2026-03-10 14:05:01,Pay Bill,Completed,500.00,\n"
            + "SCA1B2C3D5,2026-03-10 14:06:01,Pay Bill,Cancelled,700.00,\n"
            + "SCA1B2C3D6,2026-03-11 09:00:00,Business to bank,Completed,,-300.00\n";

        var file = StatementFile.Parse(Csv, MpesaLayout);

        Assert.Null(file.Error);
        Assert.Equal([500m, -300m], file.Rows.Select(row => row.Amount));
        Assert.Equal(1, file.Skipped);
    }

    [Theory]
    [InlineData("Date;Details;Amount\n2026-03-10;Interest;12.345", "Row 2")]
    [InlineData("Date;Details;Amount\n2026-03-10;Interest;abc", "Row 2")]
    [InlineData("Date;Details;Amount\n10/03/2026;Interest;12.00", "yyyy-MM-dd")]
    [InlineData("Day;Details;Amount\n2026-03-10;Interest;12.00", "No heading row")]
    [InlineData("PK\u0003\u0004spreadsheet", "not a CSV file")]
    public void AFileThatCannotBeReadIsRefusedWithTheReason(string csv, string reason)
    {
        var file = StatementFile.Parse(csv, SignedLayout);
        Assert.Contains(reason, file.Error, StringComparison.Ordinal);
        Assert.Empty(file.Rows);
    }

    [Fact]
    public void ARowWithBothMoneyInAndMoneyOutIsRefused()
    {
        Assert.Contains("Row 2", StatementFile.Parse("Date,Ref,Details,Debit,Credit\n10/03/2026,A,B,5.00,6.00", BankLayout).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void FingerprintsRepeatAcrossExportsAndTellIdenticalRowsApart()
    {
        var row = new StatementFileRow(Date, "Pay Bill", null, 100m);
        var other = row with
        {
            Amount = 200m
        };

        var first = StatementFile.Fingerprints([row, row]);
        var second = StatementFile.Fingerprints([other, row, row]);
        Assert.NotEqual(first[0], first[1]);
        Assert.Equal(first, second.Skip(1));
    }

    [Fact]
    public void ASharedReferenceIsSuggestedOverACloserDate()
    {
        var statement = Candidate(10, -500m, "CHQ000123 cleared");
        var near = Candidate(9, -500m, "Payment EFT-9 to another supplier");
        var referenced = Candidate(1, -500m, "Payment CHQ000123 to a supplier");
        Assert.Equal([new MatchSuggestion(statement.Id, referenced.Id, true)], StatementMatching.Suggest([statement], [near, referenced]));
    }

    [Fact]
    public void WithoutAReferenceOnlyAnUnambiguousPairIsSuggested()
    {
        var statement = Candidate(10, 750m, "Cash deposit");
        var ledger = Candidate(9, 750m, "Banking of takings");
        Assert.Equal([new MatchSuggestion(statement.Id, ledger.Id, false)], StatementMatching.Suggest([statement], [ledger]));

        // Two possible ledger lines, two possible statement lines, another amount, or too long a gap: a person decides.
        Assert.Empty(StatementMatching.Suggest([statement], [ledger, Candidate(8, 750m, "Banking of takings")]));
        Assert.Empty(StatementMatching.Suggest([statement, Candidate(11, 750m, "Cash deposit")], [ledger]));
        Assert.Empty(StatementMatching.Suggest([statement], [Candidate(9, -750m, "Banking of takings")]));
        Assert.Empty(StatementMatching.Suggest([Candidate(28, 750m, "Cash deposit")], [ledger]));

        // A balance brought forward may belong to an opening entry of any earlier date.
        var forward = Candidate(28, 750m, "Balance brought forward") with
        {
            IsBroughtForward = true
        };

        Assert.Single(StatementMatching.Suggest([forward], [ledger]));
    }

    [Fact]
    public void AMatchNeedsTwoLinesAndEqualSidesAndAnUndoneMatchFreesItsLines()
    {
        var match = new BankMatch(Book, Bank, "clerk") { TenantId = Guid.CreateVersion7() };
        match.AddStatementLine(Guid.CreateVersion7(), Date, 900m);
        Assert.NotNull(match.BalanceError());
        match.AddLedgerLine(Guid.CreateVersion7(), Date, 400m);
        Assert.NotNull(match.BalanceError());
        match.AddLedgerLine(Guid.CreateVersion7(), Date, 500m);
        Assert.Null(match.BalanceError());

        Assert.True(match.Undo("clerk", Now));
        Assert.False(match.Undo("clerk", Now));
        Assert.All(match.Items, item => Assert.True(item.IsReleased));
    }

    [Fact]
    public void LinesOfOneSideMatchWhenTheyCancelOut()
    {
        var match = new BankMatch(Book, Bank, "clerk");
        match.AddLedgerLine(Guid.CreateVersion7(), Date, 400m);
        match.AddLedgerLine(Guid.CreateVersion7(), Date, -400m);
        Assert.Null(match.BalanceError());
    }

    [Fact]
    public void ATransactionMovesEachAccountItNamesAndNoOther()
    {
        var transfer = new CashTransaction(Book, CashTransactionKind.Transfer, Till, Bank, null, null, Date, "DEP-1", "Banking", 100m, null, "clerk");
        Assert.Equal((-100m, 100m, 0m), (transfer.EffectOn(Till), transfer.EffectOn(Bank), transfer.EffectOn(Guid.CreateVersion7())));
        Assert.Equal(100m, Transaction(CashTransactionKind.Receipt).EffectOn(Bank));
        Assert.Equal(-100m, Transaction(CashTransactionKind.Payment).EffectOn(Bank));
    }

    [Fact]
    public void ATransactionThatNamesTheWrongSideIsRefused()
    {
        Assert.Throws<ArgumentException>(() => new CashTransaction(Book, CashTransactionKind.Transfer, Bank, Bank, null, null, Date, "A", "B", 1m, null, "clerk"));
        Assert.Throws<ArgumentException>(() => new CashTransaction(Book, CashTransactionKind.Transfer, Bank, null, Till, null, Date, "A", "B", 1m, null, "clerk"));
        Assert.Throws<ArgumentException>(() => new CashTransaction(Book, CashTransactionKind.Payment, Bank, Till, null, null, Date, "A", "B", 1m, null, "clerk"));
    }

    [Fact]
    public void OnlyAnotherPersonPostsADraftAndAPostedTransactionStays()
    {
        var payment = Transaction(CashTransactionKind.Payment);
        Assert.Throws<InvalidOperationException>(() => payment.MarkPosted(Guid.CreateVersion7(), "clerk", Now));
        payment.MarkPosted(Guid.CreateVersion7(), "approver", Now);
        Assert.Equal((CashTransactionStatus.Posted, "approver"), (payment.Status, payment.PostedBy));
        Assert.False(payment.Discard("approver", Now));
    }

    [Fact]
    public void VoidingAStatementVoidsItsLinesOnce()
    {
        var statement = new BankStatement(Book, Bank, "march.csv", new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31), 50m, 150m, 0, 0, "clerk");
        statement.BringForward();
        statement.AddLine(new StatementFileRow(Date, "Deposit", null, 100m), "key");
        Assert.Equal([(new DateOnly(2026, 2, 28), 50m, true), (Date, 100m, false)], statement.Lines.Select(line => (line.Date, line.Amount, line.IsBroughtForward)));
        Assert.True(statement.Void("clerk", Now));
        Assert.False(statement.Void("clerk", Now));
        Assert.All(statement.Lines, line => Assert.True(line.IsVoided));
    }

    private static CashTransaction Transaction(CashTransactionKind kind)
    {
        return new CashTransaction(Book, kind, Bank, null, Guid.CreateVersion7(), null, Date, "REF", "Synthetic", 100m, null, "clerk");
    }

    private static MatchCandidate Candidate(int day, decimal amount, string text)
    {
        return new MatchCandidate(Guid.CreateVersion7(), new DateOnly(2026, 3, day), amount, text);
    }
}
