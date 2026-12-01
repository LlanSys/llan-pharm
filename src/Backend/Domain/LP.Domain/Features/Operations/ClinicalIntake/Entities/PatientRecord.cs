using System.Diagnostics.CodeAnalysis;
using LP.Domain.Shared.Entities;

namespace LP.Domain.Features.Operations.ClinicalIntake.Entities;

public sealed class PatientRecord : BaseEntity
{
    private PatientRecord()
    {
    }

    [SetsRequiredMembers]
    public PatientRecord(Guid operationId, string name, DateOnly? dateOfBirth, string actorId, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        OperationId = operationId;
        Name = name.Trim();
        SearchName = Name.ToUpperInvariant();
        DateOfBirth = dateOfBirth;
        CreatedBy = actorId;
        CreatedAt = now;
    }

    public Guid OperationId { get; private set; }
    public string Name { get; private set; } = "";
    public string SearchName { get; private set; } = "";
    public DateOnly? DateOfBirth { get; private set; }
    public PatientMerge? Merge { get; private set; }

    public bool Matches(string name, DateOnly? dateOfBirth, string actorId)
    {
        return Name == name.Trim() && DateOfBirth == dateOfBirth && CreatedBy == actorId;
    }
}
