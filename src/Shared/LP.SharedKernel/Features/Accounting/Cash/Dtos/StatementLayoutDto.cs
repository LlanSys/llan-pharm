namespace LP.SharedKernel.Features.Accounting.Cash.Dtos;

/// <summary>The headings and formats of one account's CSV statements. Use Amount, or Money In with Money Out.</summary>
public sealed record StatementLayoutDto(string Delimiter, string DateColumn, string DateFormat, string DescriptionColumn, string? ReferenceColumn,
    string? AmountColumn, string? MoneyInColumn, string? MoneyOutColumn, string? StatusColumn, string? StatusValue);
