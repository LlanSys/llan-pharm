using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Cash.Entities;

/// <summary>
/// One imported statement. Its lines are kept as the bank gave them. A wrong import is voided, never deleted, and only while it
/// is the latest one and none of its lines is in use.
/// </summary>
public sealed class BankStatement : BaseEntity
{
    private readonly List<BankStatementLine> _lines = [];

    private BankStatement()
    {
    }

    [SetsRequiredMembers]
    public BankStatement(Guid bookId, Guid cashAccountId, string fileName, DateOnly fromDate, DateOnly toDate, decimal openingBalance,
        decimal closingBalance, int duplicateCount, int skippedCount, string actor)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(actor);

        if (toDate < fromDate)
        {
            throw new ArgumentException("A statement ends on or after the day it starts.", nameof(toDate));
        }

        BookId = bookId;
        CashAccountId = cashAccountId;
        FileName = fileName.Trim();
        FromDate = fromDate;
        ToDate = toDate;
        OpeningBalance = openingBalance;
        ClosingBalance = closingBalance;
        DuplicateCount = duplicateCount;
        SkippedCount = skippedCount;
        CreatedBy = actor;
    }

    public Guid BookId
    {
        get; private set;
    }
    public Guid CashAccountId
    {
        get; private set;
    }
    public string FileName { get; private set; } = "";
    public DateOnly FromDate
    {
        get; private set;
    }
    public DateOnly ToDate
    {
        get; private set;
    }
    public decimal OpeningBalance
    {
        get; private set;
    }
    public decimal ClosingBalance
    {
        get; private set;
    }
    public int DuplicateCount
    {
        get; private set;
    }
    public int SkippedCount
    {
        get; private set;
    }
    public bool IsVoided
    {
        get; private set;
    }
    public DateTimeOffset? VoidedAt
    {
        get; private set;
    }
    public string? VoidedBy
    {
        get; private set;
    }
    public IReadOnlyCollection<BankStatementLine> Lines => _lines;

    /// <summary>The account's first statement opens with what the bank already held, as a line to match with the ledger's opening balance.</summary>
    public void BringForward()
    {
        if (OpeningBalance != 0m)
        {
            Add(FromDate.AddDays(-1), "Balance brought forward", null, OpeningBalance, "brought-forward", true);
        }
    }

    public void AddLine(StatementFileRow row, string fingerprint)
    {
        ArgumentNullException.ThrowIfNull(row);
        Add(row.Date, row.Description, row.Reference, row.Amount, fingerprint, false);
    }

    public bool Void(string actor, DateTimeOffset now)
    {
        if (IsVoided)
        {
            return false;
        }

        IsVoided = true;
        VoidedAt = now;
        VoidedBy = actor;
        SetUpdatedInfo(actor, now);

        foreach (var line in _lines)
        {
            line.Void(actor, now);
        }

        return true;
    }

    private void Add(DateOnly date, string description, string? reference, decimal amount, string fingerprint, bool broughtForward)
    {
        _lines.Add(new BankStatementLine(BookId, CashAccountId, Id, _lines.Count + 1, date, description, reference, amount, fingerprint,
            broughtForward, CreatedBy)
        {
            TenantId = TenantId
        });
    }
}
