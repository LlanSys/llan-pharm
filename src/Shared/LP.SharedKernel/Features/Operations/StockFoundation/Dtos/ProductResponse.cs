namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record ProductResponse(Guid Id, string Sku, string Name, string Category, string BaseUnit, Guid? FormulationId, string Manufacturer, string RegistrationReference, bool WholeContainerOnly, string Source, string SourceVersion, string PermittedUse, string? ApprovedBy,
    int Version = 1, DateTimeOffset? RetiredAt = null, bool AllowsUndatedLots = false, long? SealedContainerUnits = null,
    long? SupplyPackUnits = null, bool AllowsOpenedContainerReview = false);
