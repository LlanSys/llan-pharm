namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record MergePatientsRequest(Guid OperationId, Guid SourceId, Guid TargetId, string Reason);
