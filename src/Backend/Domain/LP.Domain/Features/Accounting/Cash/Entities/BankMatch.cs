using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Cash.Entities;

/// <summary>
/// Statement lines and ledger lines of one cash account that are the same money. Any number can stand on each side, and both
/// sides add up to the same amount. Lines of one side alone match when they cancel out, such as a journal and its reversal.
/// A match changes no ledger entry, and an undone match stays on record.
/// </summary>
public sealed class BankMatch : BaseEntity
{
    private readonly List<BankMatchItem> _items = [];

    private BankMatch()
    {
    }

    [SetsRequiredMembers]
    public BankMatch(Guid bookId, Guid cashAccountId, string actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        CashAccountId = cashAccountId;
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
    public DateTimeOffset? UndoneAt
    {
        get; private set;
    }
    public string? UndoneBy
    {
        get; private set;
    }
    public IReadOnlyCollection<BankMatchItem> Items => _items;

    public void AddStatementLine(Guid lineId, DateOnly date, decimal amount)
    {
        _items.Add(new BankMatchItem(Id, lineId, null, date, amount, CreatedBy) { TenantId = TenantId });
    }

    public void AddLedgerLine(Guid lineId, DateOnly date, decimal amount)
    {
        _items.Add(new BankMatchItem(Id, null, lineId, date, amount, CreatedBy) { TenantId = TenantId });
    }

    /// <summary>Returns why the two sides are not the same money, or null when they are.</summary>
    public string? BalanceError()
    {
        if (_items.Count < 2)
        {
            return "Choose at least two lines to match.";
        }

        var statement = _items.Where(item => item.StatementLineId.HasValue).Sum(item => item.Amount);
        var ledger = _items.Where(item => item.JournalLineId.HasValue).Sum(item => item.Amount);
        return statement == ledger
            ? null
            : FormattableString.Invariant($"The statement lines add up to {statement:0.00} and the ledger lines to {ledger:0.00}. They must be equal.");
    }

    public bool Undo(string actor, DateTimeOffset now)
    {
        if (UndoneAt.HasValue)
        {
            return false;
        }

        UndoneAt = now;
        UndoneBy = actor;
        SetUpdatedInfo(actor, now);

        foreach (var item in _items)
        {
            item.Release(actor, now);
        }

        return true;
    }
}
