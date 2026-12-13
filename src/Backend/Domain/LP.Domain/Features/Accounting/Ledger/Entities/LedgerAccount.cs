using System.Diagnostics.CodeAnalysis;
using LP.Domain.Features.Accounting.Ledger.Enums;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

public sealed class LedgerAccount : BaseEntity
{
    private LedgerAccount()
    {
    }

    [SetsRequiredMembers]
    public LedgerAccount(Guid bookId, string code, string name, AccountType type, Guid? parentId, bool isHeader,
        bool isControl, bool requiresBranch, string? systemKey, string actor)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Type = type;
        ParentId = parentId;
        IsHeader = isHeader;
        IsControl = isControl && !isHeader;
        RequiresBranch = requiresBranch && !isHeader;
        SystemKey = string.IsNullOrWhiteSpace(systemKey) ? null : systemKey.Trim();
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public string Code { get; private set; } = "";
    public string Name { get; private set; } = "";
    public AccountType Type { get; private set; }
    public Guid? ParentId { get; private set; }

    /// <summary>Header accounts group others in reports and never take postings.</summary>
    public bool IsHeader { get; private set; }

    /// <summary>Control accounts are posted only by their subledger, never by a manual journal.</summary>
    public bool IsControl { get; private set; }

    public bool RequiresBranch { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Stable key for accounts the ledger itself relies on, such as retained earnings.</summary>
    public string? SystemKey { get; private set; }

    public bool AcceptsPostings => IsActive && !IsHeader;

    public void Update(string name, bool requiresBranch, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name.Trim();
        RequiresBranch = requiresBranch && !IsHeader;
        SetUpdatedInfo(actor, now);
    }

    public void SetActive(bool active, string actor, DateTimeOffset now)
    {
        IsActive = active;
        SetUpdatedInfo(actor, now);
    }
}
