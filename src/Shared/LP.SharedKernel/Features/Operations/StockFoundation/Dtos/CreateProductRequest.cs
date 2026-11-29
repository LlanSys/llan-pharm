namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreateProductRequest(string Sku, string Name, string Category, string BaseUnit, Guid? FormulationId, string Manufacturer, string RegistrationReference, bool WholeContainerOnly, string Source, string SourceVersion, string PermittedUse);
