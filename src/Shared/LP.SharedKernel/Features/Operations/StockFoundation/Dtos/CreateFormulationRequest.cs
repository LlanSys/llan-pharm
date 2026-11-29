namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreateFormulationRequest(string Name, string DosageForm, string Route, string Release, string Source, string SourceVersion, string PermittedUse, IReadOnlyList<FormulationComponentRequest> Components);
