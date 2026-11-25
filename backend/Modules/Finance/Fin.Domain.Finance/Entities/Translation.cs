// Entity một đoạn chữ giao diện và bản dịch tiếng Đức của nó.
using System.Security.Cryptography;
using System.Text;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Một đoạn chữ giao diện: chữ tiếng Việt gốc như hiện trên màn hình và bản dịch tiếng Đức do admin nhập.
    /// Số trong chữ gốc được thay bằng {0}, {1}… nên "Trang 2 / 5" và "Trang 3 / 9" dùng chung một dòng.
    /// </summary>
    public sealed class Translation
    {
        public const int SourceMaxLength = 1000;
        public const int TextMaxLength = 2000;
        public const int DiscoverBatchMax = 300;
        public const int PagesMaxLength = 500;
        public const int PageMaxLength = 100;

        /// <summary>
        /// Khóa của dòng: SHA-256 của chữ gốc, vì chữ gốc quá dài để làm chỉ mục duy nhất trong MySQL (utf8mb4).
        /// </summary>
        public string SourceHash { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public string? De { get; set; }
        /// <summary>Admin chọn không dịch (dữ liệu shop lỡ gom từ màn hình, tên thương hiệu…); ẩn khỏi danh sách.</summary>
        public bool Ignored { get; set; }
        /// <summary>
        /// Các trang web đã hiện chữ này, dạng đường dẫn cách nhau bằng dấu phẩy ("/reports,/incomes"); dùng để mở đúng trang
        /// khi admin muốn xem chữ nằm ở đâu. NULL = chưa ghi nhận trang nào (chữ gom trước khi có cột này).
        /// </summary>
        public string? Pages { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        /// <summary>Mã SHA-256 (chữ thường, dạng hex) của chữ gốc.</summary>
        public static string HashOf(string source) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source))).ToLowerInvariant();

        /// <summary>
        /// Chuẩn hóa chữ gốc giống frontend: bỏ khoảng trắng hai đầu, gộp khoảng trắng giữa thành một dấu cách.
        /// </summary>
        public static string Normalize(string? source) =>
            string.Join(' ', (source ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
