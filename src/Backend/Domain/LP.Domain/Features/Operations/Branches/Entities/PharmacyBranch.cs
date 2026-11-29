using LP.Domain.Shared.Entities;
namespace LP.Domain.Features.Operations.Branches.Entities;

public sealed class PharmacyBranch : BaseEntity
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public bool IsActive { get; private set; } = true;

    public void Deactivate(string actor, DateTimeOffset now)
    {
        IsActive = false;
        SetUpdatedInfo(actor, now);
    }
}
