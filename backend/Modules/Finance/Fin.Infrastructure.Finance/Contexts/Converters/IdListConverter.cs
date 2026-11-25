// Bộ đổi kiểu EF: danh sách id ↔ chuỗi "1,2,3" lưu trong database.
using System.Globalization;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Fin.Infrastructure.Finance.Contexts.Converters
{
    /// <summary>Lưu List&lt;long&gt; thành chuỗi id cách nhau bởi dấu phẩy.</summary>
    public static class IdListConverter
    {
        /// <summary>Đổi danh sách id sang chuỗi khi lưu, và ngược lại khi đọc.</summary>
        public static ValueConverter<List<long>, string> Converter { get; } = new(
            ids => Join(ids),
            text => Split(text));

        /// <summary>So sánh hai danh sách theo chuỗi đã ghép, để EF nhận ra khi danh sách thay đổi.</summary>
        public static ValueComparer<List<long>> Comparer { get; } = new(
            (left, right) => Join(left!) == Join(right!),
            ids => Join(ids).GetHashCode(StringComparison.Ordinal),
            ids => ids.ToList());

        /// <summary>Ghép id thành chuỗi "1,2,3".</summary>
        private static string Join(IEnumerable<long> ids) =>
            string.Join(",", ids.Select(id => id.ToString(CultureInfo.InvariantCulture)));

        /// <summary>Tách chuỗi thành danh sách id; bỏ phần không phải số hoặc ≤ 0.</summary>
        private static List<long> Split(string? text) =>
            (text ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => long.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : 0)
                .Where(id => id > 0)
                .ToList();
    }
}
