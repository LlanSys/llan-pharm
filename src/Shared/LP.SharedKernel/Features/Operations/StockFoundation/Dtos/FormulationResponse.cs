namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record FormulationResponse(Guid Id, string Name, string DosageForm, string Route, string Release, string Source, string SourceVersion, string PermittedUse, string? VerifiedBy, IReadOnlyList<FormulationComponentRequest> Components);
