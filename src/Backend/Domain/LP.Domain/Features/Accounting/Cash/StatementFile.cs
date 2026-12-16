using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LP.Domain.Features.Accounting.Ledger;

namespace LP.Domain.Features.Accounting.Cash;

/// <summary>Reads a CSV bank or M-Pesa statement by its account's layout. A file is read whole or refused with the row that is wrong.</summary>
public static class StatementFile
{
    public const int MaxRows = 5_000;
    public const int MaxDescription = 500;
    public const int MaxReference = 100;

    public static StatementFileResult Parse(string content, StatementLayout layout)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(layout);

        if (content.StartsWith("PK", StringComparison.Ordinal) || content.Contains('\0', StringComparison.Ordinal))
        {
            return StatementFileResult.Refused("This is not a CSV file. Save the statement as CSV and choose that file.");
        }

        var records = Records(content, layout.Delimiter[0]);
        var needed = layout.Columns.ToArray();
        var heading = records.FindIndex(record => needed.All(column => IndexOf(record.Fields, column) >= 0));

        if (heading < 0)
        {
            return StatementFileResult.Refused($"No heading row has all of these columns: {string.Join(", ", needed)}. Check the account's statement layout.");
        }

        var headings = records[heading].Fields;
        var rows = new List<StatementFileRow>();
        var skipped = 0;

        foreach (var record in records.Skip(heading + 1))
        {
            if (record.Fields.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            string Field(string? column)
            {
                var index = column is null ? -1 : IndexOf(headings, column);
                return index >= 0 && index < record.Fields.Count ? record.Fields[index].Trim() : "";
            }

            if (layout.StatusColumn is not null && !string.Equals(Field(layout.StatusColumn), layout.StatusValue, StringComparison.OrdinalIgnoreCase))
            {
                skipped++;
                continue;
            }

            var dateText = Field(layout.DateColumn);

            // Total and closing balance rows carry no date. The balance check on import catches a real row lost this way.
            if (dateText.Length == 0)
            {
                skipped++;
                continue;
            }

            if (!DateTime.TryParseExact(dateText, layout.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var date))
            {
                return StatementFileResult.Refused($"Row {record.Row}: the date \"{Clip(dateText, 40)}\" does not match the format {layout.DateFormat}.");
            }

            if (!Amount(layout, Field, out var amount))
            {
                return StatementFileResult.Refused($"Row {record.Row}: the amount is not a number with at most two decimals, or both money in and money out are filled.");
            }

            if (amount == 0m)
            {
                skipped++;
                continue;
            }

            if (rows.Count == MaxRows)
            {
                return StatementFileResult.Refused($"The file has more than {MaxRows} rows. Export a shorter period.");
            }

            var reference = Field(layout.ReferenceColumn);
            var description = Field(layout.DescriptionColumn);
            rows.Add(new StatementFileRow(DateOnly.FromDateTime(date), Clip(description.Length == 0 ? "No description" : description, MaxDescription),
                reference.Length == 0 ? null : Clip(reference, MaxReference), amount));
        }

        return new StatementFileResult(rows, skipped, null);
    }

    /// <summary>
    /// A key per row that is the same whenever the same period is exported again. Identical rows on one day are told apart by
    /// their count, so a true repeat is kept while an overlapping export adds nothing twice.
    /// </summary>
    public static IReadOnlyList<string> Fingerprints(IReadOnlyList<StatementFileRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var seen = new Dictionary<StatementFileRow, int>();
        var keys = new string[rows.Count];

        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var occurrence = seen[row] = seen.GetValueOrDefault(row) + 1;
            var text = string.Create(CultureInfo.InvariantCulture,
                $"{row.Date:yyyy-MM-dd}\u001f{row.Amount:0.00}\u001f{row.Reference}\u001f{row.Description}\u001f{occurrence}");

            keys[index] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }

        return keys;
    }

    private static bool Amount(StatementLayout layout, Func<string?, string> field, out decimal amount)
    {
        if (layout.AmountColumn is not null)
        {
            return Number(field(layout.AmountColumn), out amount);
        }

        amount = 0m;

        if (!Number(field(layout.MoneyInColumn), out var moneyIn) || !Number(field(layout.MoneyOutColumn), out var moneyOut)
            || (moneyIn != 0m && moneyOut != 0m))
        {
            return false;
        }

        // Some exports show money out as a negative number and some as a positive one.
        amount = Math.Abs(moneyIn) - Math.Abs(moneyOut);
        return true;
    }

    private static bool Number(string text, out decimal value)
    {
        value = 0m;

        if (text.Length == 0 || text == "-")
        {
            return true;
        }

        const NumberStyles Styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands
            | NumberStyles.AllowParentheses | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;

        return decimal.TryParse(text, Styles, CultureInfo.InvariantCulture, out value) && LedgerAmounts.IsValid(Math.Abs(value));
    }

    private static int IndexOf(List<string> fields, string column)
    {
        return fields.FindIndex(field => string.Equals(field.Trim(), column, StringComparison.OrdinalIgnoreCase));
    }

    private static string Clip(string text, int length)
    {
        return text.Length <= length ? text : text[..length];
    }

    /// <summary>Splits CSV text into records: quoted fields may hold the delimiter, doubled quotes and line breaks.</summary>
    private static List<(int Row, List<string> Fields)> Records(string content, char delimiter)
    {
        var records = new List<(int Row, List<string> Fields)>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        var row = 1;
        var start = 1;

        void EndRecord()
        {
            fields.Add(field.ToString());
            field.Clear();
            records.Add((start, fields));
            fields = [];
        }

        for (var index = content.StartsWith('﻿') ? 1 : 0; index < content.Length; index++)
        {
            var current = content[index];

            if (current == '\n')
            {
                row++;
            }

            if (quoted)
            {
                if (current != '"')
                {
                    field.Append(current);
                }
                else if (index + 1 < content.Length && content[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    quoted = false;
                }
            }
            else if (current == '"' && string.IsNullOrWhiteSpace(field.ToString()))
            {
                field.Clear();
                quoted = true;
            }
            else if (current == delimiter)
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else if (current == '\n')
            {
                EndRecord();
                start = row;
            }
            else if (current != '\r')
            {
                field.Append(current);
            }
        }

        if (field.Length > 0 || fields.Count > 0)
        {
            EndRecord();
        }

        return records;
    }
}
