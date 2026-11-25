// Các hàm dùng chung cho chức năng dịch giao diện.
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;

namespace Fin.Service.Finance.UseCases.Translations
{
    /// <summary>Hàm dùng chung của chức năng dịch.</summary>
    internal static class TranslationRules
    {
        /// <summary>Làm sạch bản dịch: để trống nghĩa là "chưa dịch" nên lưu NULL thay vì chuỗi rỗng.</summary>
        public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        /// <summary>Đổi dòng từ điển thành dạng trả về cho frontend.</summary>
        public static TranslationResponse ToResponse(Translation row) =>
            new() { Source = row.Source, De = row.De, Ignored = row.Ignored, Pages = PagesOf(row) };

        /// <summary>Tạo dòng từ điển mới (chưa dịch) cho một chữ gốc.</summary>
        public static Translation NewRow(string source) => new() { SourceHash = Translation.HashOf(source), Source = source };

        /// <summary>
        /// Các trường đổi giữa hai trạng thái của một chữ (bản dịch `de`, cờ bỏ qua `ignored` ghi "true" / "false") để ghi
        /// lịch sử; không đổi gì thì rỗng.
        /// </summary>
        public static Dictionary<string, AuditChange> Changes((string? De, bool Ignored) before, (string? De, bool Ignored) after)
        {
            var changes = new Dictionary<string, AuditChange>();
            if (before.De != after.De)
            {
                changes["de"] = new AuditChange(before.De, after.De);
            }
            if (before.Ignored != after.Ignored)
            {
                changes["ignored"] = new AuditChange(before.Ignored ? "true" : "false", after.Ignored ? "true" : "false");
            }
            return changes;
        }

        /// <summary>Đường dẫn trang đã bỏ khoảng trắng; trống thì null.</summary>
        public static string? CleanPage(string? page) => string.IsNullOrWhiteSpace(page) ? null : page.Trim();

        /// <summary>Danh sách trang đã ghi của dòng (cột pages tách theo dấu phẩy).</summary>
        public static List<string> PagesOf(Translation row) =>
            (row.Pages ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        /// <summary>
        /// Ghi thêm `page` vào danh sách trang của dòng; trả về true nếu có thay đổi. Không ghi khi không có trang, trang đã
        /// có, hoặc cột đã đầy (500 ký tự): khi đó các trang đã ghi vẫn đủ để mở xem chữ.
        /// </summary>
        public static bool AddPage(Translation row, string? page)
        {
            var pages = PagesOf(row);
            if (page is null || pages.Contains(page))
            {
                return false;
            }
            var joined = string.Join(',', pages.Append(page));
            if (joined.Length > Translation.PagesMaxLength)
            {
                return false;
            }
            row.Pages = joined;
            return true;
        }
    }
}
