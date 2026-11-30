namespace LP.SharedKernel.Features.Operations.StockAuthority.Dtos;

public sealed record CompleteUnusedBudgetReturnRequest(UnusedBudgetReturnProof Proof, string Reason);
