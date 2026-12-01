namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record RecordPrescriptionIntakeRequest(Guid OperationId, Guid PatientId, string Source, string Prescriber,
    string PrescriberReference, DateOnly IssuedOn, DateOnly? ValidThrough);
