using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LP.Application.Features.Accounting.Posting;

/// <summary>Writes and reads what a source sent in one canonical form, so equal content always gives equal text.</summary>
internal static class SourcePayload
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new JsonStringEnumConverter(), new PlainDecimalConverter() }
    };

    public static string Write(SalePosting sale)
    {
        return JsonSerializer.Serialize(sale with
        {
            SaleKey = sale.SaleKey.Trim(),
            Reference = sale.Reference.Trim(),
            RecordedAt = sale.RecordedAt.ToUniversalTime(),
            ReturnOfSaleKey = sale.ReturnOfSaleKey?.Trim()
        }, Options);
    }

    public static string Write(SettlementPosting settlement)
    {
        return JsonSerializer.Serialize(settlement with
        {
            SettlementKey = settlement.SettlementKey.Trim(),
            Reference = settlement.Reference.Trim(),
            RecordedAt = settlement.RecordedAt.ToUniversalTime()
        }, Options);
    }

    public static T Read<T>(string payload)
    {
        return JsonSerializer.Deserialize<T>(payload, Options) ?? throw new InvalidOperationException("A source posting has no content.");
    }

    /// <summary>10, 10.0 and 10.00 are the same amount and are written the same way.</summary>
    private sealed class PlainDecimalConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.GetDecimal();
        }

        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
        {
            writer.WriteRawValue(value.ToString("0.############################", CultureInfo.InvariantCulture));
        }
    }
}
