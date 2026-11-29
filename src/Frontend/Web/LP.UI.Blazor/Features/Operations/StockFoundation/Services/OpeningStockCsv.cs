using System.Globalization;
using Microsoft.VisualBasic.FileIO;
using LP.SharedKernel.Features.Operations.StockFoundation.Dtos;

namespace LP.UI.Blazor.Features.Operations.StockFoundation.Services;
internal static class OpeningStockCsv
{
    internal static IReadOnlyList<OpeningImportRow> Read(TextReader reader)
    {
        using var parser = new TextFieldParser(reader)
        {
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = true
        };

        parser.SetDelimiters(",");
        var header = parser.ReadFields();
        string[] expected = ["Sku", "Lot", "ExpiryDate", "BaseQuantity", "BaseUnitCost"];

        if (header is null || !header.SequenceEqual(expected, StringComparer.OrdinalIgnoreCase))
        {
            throw new FormatException("Use columns Sku,Lot,ExpiryDate,BaseQuantity,BaseUnitCost.");
        }

        var rows = new List<OpeningImportRow>();

        while (!parser.EndOfData)
        {
            if (rows.Count >= 100)
            {
                throw new FormatException("Import no more than 100 rows at a time.");
            }

            var fields = parser.ReadFields();

            if (fields is null || fields.Length != 5 || !DateOnly.TryParseExact(fields[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiry) || !long.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out var quantity) || !decimal.TryParse(fields[4], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cost))
            {
                throw new FormatException($"Row {rows.Count + 2} needs five columns, a yyyy-MM-dd expiry, a whole quantity and a decimal cost.");
            }

            rows.Add(new OpeningImportRow(fields[0], fields[1], expiry, quantity, cost));
        }

        if (rows.Count == 0)
        {
            throw new FormatException("The import contains no stock rows.");
        }

        return rows;
    }
}
