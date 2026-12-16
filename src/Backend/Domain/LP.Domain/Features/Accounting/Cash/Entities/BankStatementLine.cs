using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Cash.Entities;

/// <summary>One line of an imported statement. Money in is positive and money out is negative.</summary>
public sealed class BankStatementLine : BaseEntity
{
    private BankStatementLine()
    {
    }

    [SetsRequiredMembers]
    internal BankStatementLine(Guid bookId, Guid cashAccountId, Guid statementId, int lineNumber, DateOnly date, string description,
        string? reference, decimal amount, string fingerprint, bool isBroughtForward, string actor)
    {
        BookId = bookId;
        CashAccountId = cashAccountId;
        StatementId = statementId;
        LineNumber = lineNumber;
        Date = date;
        Description = description;
        Reference = reference;
        Amount = amount;
        Fingerprint = fingerprint;
        IsBroughtForward = isBroughtForward;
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
    public Guid StatementId
    {
        get; private set;
    }
    public int LineNumber
    {
        get; private set;
    }
    public DateOnly Date
    {
        get; private set;
    }
    public string Description { get; private set; } = "";
    public string? Reference
    {
        get; private set;
    }
    public decimal Amount
    {
        get; private set;
    }

    /// <summary>Unique per account among lines that are not voided, so an overlapping export adds no line twice.</summary>
    public string Fingerprint { get; private set; } = "";

    public bool IsBroughtForward
    {
        get; private set;
    }
    public bool IsVoided
    {
        get; private set;
    }

    internal void Void(string actor, DateTimeOffset now)
    {
        IsVoided = true;
        SetUpdatedInfo(actor, now);
    }
}
