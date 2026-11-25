// Các hàm dùng chung cho chức năng dịch giao diện.
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Service.Finance.UseCases.Translations
{
    /// <summary>Hàm dùng chung của chức năng dịch.</summary>
    internal static class TranslationRules
    {
        /// <summary>Làm sạch bản dịch: để trống nghĩa là "chưa dịch" nên lưu NULL thay vì chuỗi rỗng.</summary>
        public static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        /// <summary>Đổi dòng từ điển thành dạng trả về cho frontend.</summary>
        public static TranslationResponse ToResponse(Translation row) => new() { Source = row.Source, De = row.De, Ignored = row.Ignored };

        /// <summary>Tạo dòng từ điển mới (chưa dịch) cho một chữ gốc.</summary>
        public static Translation NewRow(string source) => new() { SourceHash = Translation.HashOf(source), Source = source };
    }
}
