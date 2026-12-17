namespace LP.SharedKernel.Features.Accounting.Ledger.Dtos;

/// <summary>Income counts up and costs count up, so a normal figure is positive in every section.</summary>
public sealed record ProfitAndLossRow(string Section, Guid AccountId, string Code, string Name, ProfitFigures Figures);
