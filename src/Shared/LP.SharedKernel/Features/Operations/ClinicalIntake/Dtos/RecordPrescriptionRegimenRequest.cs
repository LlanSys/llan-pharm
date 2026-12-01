namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record RecordPrescriptionRegimenRequest(Guid OperationId, Guid LineId, int ExpectedRevision, Guid ProductId,
    string Pattern, string OriginalInstructions, string? ClarificationReference,
    IReadOnlyList<PrescriptionRegimenSegment> Segments);
