using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

/// <summary>One set of books per legal owner, kept in the owner's functional currency.</summary>
public sealed class AccountingBook : BaseEntity
{
    private AccountingBook()
    {
    }

    [SetsRequiredMembers]
    public AccountingBook(Guid legalOwnerId, string code, string name, string currency, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(currency);
        ArgumentNullException.ThrowIfNull(actor);
        LegalOwnerId = legalOwnerId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Currency = currency.Trim().ToUpperInvariant();
        CreatedBy = actor;
    }

    public Guid LegalOwnerId { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Currency { get; private set; } = "KES";
    public long LastJournalNumber { get; private set; }

    /// <summary>Journal numbers are gapless per book and assigned only when a journal posts.</summary>
    public long TakeJournalNumber(string actor, DateTimeOffset now)
    {
        LastJournalNumber++;
        SetUpdatedInfo(actor, now);
        return LastJournalNumber;
    }
}
