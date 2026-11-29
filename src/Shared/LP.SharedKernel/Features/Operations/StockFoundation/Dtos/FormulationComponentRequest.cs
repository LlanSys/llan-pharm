namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record FormulationComponentRequest(Guid IngredientId, decimal Numerator, string NumeratorUnit, decimal Denominator, string DenominatorUnit);
