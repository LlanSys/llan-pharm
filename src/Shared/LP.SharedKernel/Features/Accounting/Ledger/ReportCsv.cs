using System.Globalization;
using System.Text;

namespace LP.SharedKernel.Features.Accounting.Ledger;

/// <summary>
/// Writes report rows as CSV for a spreadsheet. Numbers and dates use the invariant culture. Text that a spreadsheet would run as a
/// formula is written with a leading apostrophe, because account names are typed by people.
/// </summary>
public static class ReportCsv
{
    private const string FormulaStarts = "=+-@\t\r";

    public static string Build(IEnumerable<IReadOnlyList<object?>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var text = new StringBuilder();

        foreach (var row in rows)
        {
            text.AppendJoin(',', row.Select(Cell)).Append("\r\n");
        }

        return text.ToString();
    }

    private static string Cell(object? value)
    {
        return value switch
        {
            null => "",
            decimal amount => amount.ToString("0.00", CultureInfo.InvariantCulture),
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IFormattable number and not Enum => number.ToString(null, CultureInfo.InvariantCulture),
            _ => Text(value.ToString() ?? "")
        };
    }

    private static string Text(string value)
    {
        if (value.Length > 0 && FormulaStarts.Contains(value[0], StringComparison.Ordinal))
        {
            value = "'" + value;
        }

        return value.AsSpan().IndexOfAny("\",\r\n") < 0 ? value : $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
