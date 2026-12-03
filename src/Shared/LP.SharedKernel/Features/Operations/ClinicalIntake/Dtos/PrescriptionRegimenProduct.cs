namespace LP.SharedKernel.Features.Operations.ClinicalIntake.Dtos;

public sealed record PrescriptionRegimenProduct(Guid ProductId, Guid FormulationId, string Name, string BaseUnit, string Route, string SourceVersion, int CatalogVersion = 1);
