using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Cash.Entities;

/// <summary>One side's line in a match: a statement line or a posted ledger line, with its date and signed amount.</summary>
public sealed class BankMatchItem : BaseEntity
{
    private BankMatchItem()
    {
    }

    [SetsRequiredMembers]
    internal BankMatchItem(Guid matchId, Guid? statementLineId, Guid? journalLineId, DateOnly date, decimal amount, string actor)
    {
        MatchId = matchId;
        StatementLineId = statementLineId;
        JournalLineId = journalLineId;
        Date = date;
        Amount = amount;
        CreatedBy = actor;
    }

    public Guid MatchId
    {
        get; private set;
    }
    public Guid? StatementLineId
    {
        get; private set;
    }
    public Guid? JournalLineId
    {
        get; private set;
    }
    public DateOnly Date
    {
        get; private set;
    }
    public decimal Amount
    {
        get; private set;
    }

    /// <summary>Set when the match is undone, which frees the line for another match.</summary>
    public bool IsReleased
    {
        get; private set;
    }

    internal void Release(string actor, DateTimeOffset now)
    {
        IsReleased = true;
        SetUpdatedInfo(actor, now);
    }
}
