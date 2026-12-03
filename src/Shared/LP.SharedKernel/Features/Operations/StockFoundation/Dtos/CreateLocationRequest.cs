namespace LP.SharedKernel.Features.Operations.StockFoundation.Dtos;
public sealed record CreateLocationRequest(Guid BranchId, string Code, string Name, string Kind);
