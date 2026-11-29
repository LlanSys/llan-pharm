using LP.Domain.Shared.Entities;
using LP.Domain.Shared.Contracts.Common;

namespace LP.Domain.Features.Operations.StockFoundation.Entities;
public abstract class CatalogRecord : BaseEntity, ISoftDeletable
{
    public void MarkAsDeleted(string deletedBy, DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedBy = deletedBy;
        DeletedAt = now;
        SetUpdatedInfo(deletedBy, now);
    }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
}
