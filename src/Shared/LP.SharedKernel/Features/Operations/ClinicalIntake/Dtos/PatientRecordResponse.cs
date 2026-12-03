namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PatientRecordResponse(Guid Id, string Name, DateOnly? DateOfBirth, Guid? MergedIntoId);
