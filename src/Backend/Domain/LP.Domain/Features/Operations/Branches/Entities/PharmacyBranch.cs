using LP.Domain.Shared.Entities;
namespace LP.Domain.Features.Operations.Branches.Entities;

public sealed class PharmacyBranch : BaseEntity
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public Guid? LegalOwnerId { get; private set; }
    public string TimeZoneId { get; private set; } = "Africa/Nairobi";

    public bool BindOwner(Guid ownerId, string timeZoneId, string actor, DateTimeOffset now)
    {
        if (LegalOwnerId.HasValue && LegalOwnerId != ownerId) { return false; }
        LegalOwnerId = ownerId; TimeZoneId = timeZoneId; SetUpdatedInfo(actor, now); return true;
    }
    public bool IsActive { get; private set; } = true;

    public void Deactivate(string actor, DateTimeOffset now)
    {
        IsActive = false;
        SetUpdatedInfo(actor, now);
    }
}
