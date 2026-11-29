namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record PageResponse<T>(IReadOnlyList<T> Items, bool HasMore);
