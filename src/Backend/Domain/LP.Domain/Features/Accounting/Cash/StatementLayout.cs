namespace LP.Domain.Features.Accounting.Cash;

/// <summary>
/// How one account's CSV statements are read. Columns are named by their heading, so extra columns and lines above the heading
/// row do not matter. Amounts are either one signed column (money in positive) or separate money in and money out columns.
/// When a status column is set, only rows with the given status are read.
/// </summary>
public sealed record StatementLayout(string Delimiter, string DateColumn, string DateFormat, string DescriptionColumn, string? ReferenceColumn,
    string? AmountColumn, string? MoneyInColumn, string? MoneyOutColumn, string? StatusColumn, string? StatusValue)
{
    public IEnumerable<string> Columns => new[]
    {
        DateColumn, DescriptionColumn, ReferenceColumn, AmountColumn, MoneyInColumn, MoneyOutColumn, StatusColumn
    }.OfType<string>();
}
