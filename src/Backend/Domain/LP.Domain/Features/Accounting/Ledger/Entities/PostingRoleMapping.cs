using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Accounting.Ledger.Entities;

/// <summary>Maps a posting role used by an automatic source, such as "inventory", to an account of one book.</summary>
public sealed class PostingRoleMapping : BaseEntity
{
    private PostingRoleMapping()
    {
    }

    [SetsRequiredMembers]
    public PostingRoleMapping(Guid bookId, string role, Guid accountId, string actor)
    {
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(actor);
        BookId = bookId;
        Role = role.Trim().ToLowerInvariant();
        AccountId = accountId;
        CreatedBy = actor;
    }

    public Guid BookId { get; private set; }
    public string Role { get; private set; } = "";
    public Guid AccountId { get; private set; }

    public void Reassign(Guid accountId, string actor, DateTimeOffset now)
    {
        AccountId = accountId;
        SetUpdatedInfo(actor, now);
    }
}
