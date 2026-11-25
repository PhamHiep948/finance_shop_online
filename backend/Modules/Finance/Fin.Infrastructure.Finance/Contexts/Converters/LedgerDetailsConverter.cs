// Bộ đổi kiểu EF: LedgerDetails ↔ JSON trong cột details.
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fin.Domain.Finance.Entities;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Fin.Infrastructure.Finance.Contexts.Converters
{
    /// <summary>Lưu chi tiết khoản thu / chi thành JSON.</summary>
    public static class LedgerDetailsConverter
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            Converters = { new LenientDecimalConverter() },
        };

        /// <summary>Đổi chi tiết sang JSON khi lưu, và ngược lại khi đọc.</summary>
        public static ValueConverter<LedgerDetails, string> Converter { get; } = new(
            details => Serialize(details),
            json => Deserialize(json));

        /// <summary>So sánh theo JSON để EF nhận ra thay đổi (kể cả khi sửa trực tiếp bên trong đối tượng).</summary>
        public static ValueComparer<LedgerDetails> Comparer { get; } = new(
            (left, right) => Serialize(left!) == Serialize(right!),
            details => Serialize(details).GetHashCode(StringComparison.Ordinal),
            details => Deserialize(Serialize(details)));

        /// <summary>Đổi chi tiết thành chuỗi JSON.</summary>
        public static string Serialize(LedgerDetails details) => JsonSerializer.Serialize(details, JsonOptions);

        /// <summary>
        /// Đọc JSON thành chi tiết. Rỗng thì trả chi tiết trống. Dòng do backend cũ ghi có thể chứa JSON lỗi: khi đó cũng
        /// trả chi tiết trống để một dòng hỏng không làm hỏng cả danh sách.
        /// </summary>
        public static LedgerDetails Deserialize(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new LedgerDetails();
            }

            try
            {
                return JsonSerializer.Deserialize<LedgerDetails>(json, JsonOptions) ?? new LedgerDetails();
            }
            catch (JsonException)
            {
                return new LedgerDetails();
            }
        }

        /// <summary>Đọc số tiền dễ dãi: nhận số, chuỗi số; giá trị khác thì coi là trống.</summary>
        private sealed class LenientDecimalConverter : JsonConverter<decimal?>
        {
            /// <summary>Đọc một số tiền từ JSON (số hoặc chuỗi số); kiểu khác thì bỏ qua và trả null.</summary>
            public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.Number:
                        return reader.GetDecimal();
                    case JsonTokenType.String:
                        var text = reader.GetString();
                        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;
                    default:
                        reader.Skip();
                        return null;
                }
            }

            /// <summary>Ghi số tiền ra JSON (null thì ghi null).</summary>
            public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
            {
                if (value is null)
                {
                    writer.WriteNullValue();
                }
                else
                {
                    writer.WriteNumberValue(value.Value);
                }
            }
        }
    }
}
