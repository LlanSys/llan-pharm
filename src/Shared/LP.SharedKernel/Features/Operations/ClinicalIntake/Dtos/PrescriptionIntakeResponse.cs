namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionIntakeResponse(Guid Id, Guid OriginalPatientId, string Source, string Prescriber,
    string PrescriberReference, DateOnly IssuedOn, DateOnly? ValidThrough, DateTimeOffset RecordedAt);
