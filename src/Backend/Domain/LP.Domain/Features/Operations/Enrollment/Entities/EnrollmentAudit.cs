using LP.Domain.Shared.Entities;
namespace LP.Domain.Features.Operations.Enrollment.Entities;

public sealed class EnrollmentAudit : BaseEntity
{
    public Guid BranchId { get; init; }
    public Guid? DeviceId { get; init; }
    public required string Action { get; init; }
    public required string ActorId { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string? Reason { get; init; }
}
