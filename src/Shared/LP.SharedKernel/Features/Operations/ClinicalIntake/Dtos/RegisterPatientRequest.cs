namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record RegisterPatientRequest(Guid OperationId, string Name, DateOnly? DateOfBirth);
