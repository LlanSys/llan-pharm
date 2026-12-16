using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Cash.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Cash.Entities;

/// <summary>
/// A registered bank, M-Pesa or branch cash account: one ledger account, and one branch of it when that ledger account needs a
/// branch. Once registered, its ledger account takes no manual journals; money moves through cash transactions and subledgers.
/// </summary>
public sealed class CashAccount : BaseEntity
{
    private CashAccount()
    {
    }

    [SetsRequiredMembers]
    public CashAccount(Guid bookId, Guid accountId, Guid? branchId, CashAccountKind kind, string name, string? accountNumber,
        StatementLayout? layout, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        AccountId = accountId;
        BranchId = branchId;
        Kind = kind;
        CreatedBy = actor;
        Apply(name, accountNumber, layout);
    }

    public Guid BookId
    {
        get; private set;
    }
    public Guid AccountId
    {
        get; private set;
    }
    public Guid? BranchId
    {
        get; private set;
    }
    public CashAccountKind Kind
    {
        get; private set;
    }
    public string Name { get; private set; } = "";

    /// <summary>The bank account, paybill or till number, for people to recognise the account.</summary>
    public string? AccountNumber
    {
        get; private set;
    }

    public StatementLayout? Layout
    {
        get; private set;
    }
    public bool IsActive { get; private set; } = true;

    public void Update(string name, string? accountNumber, StatementLayout? layout, bool isActive, string actor, DateTimeOffset now)
    {
        Apply(name, accountNumber, layout);
        IsActive = isActive;
        SetUpdatedInfo(actor, now);
    }

    private void Apply(string name, string? accountNumber, StatementLayout? layout)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (Kind == CashAccountKind.Cash && layout is not null)
        {
            throw new ArgumentException("A cash account has no statement to read.", nameof(layout));
        }

        Name = name.Trim();
        AccountNumber = string.IsNullOrWhiteSpace(accountNumber) ? null : accountNumber.Trim();
        Layout = layout;
    }
}
