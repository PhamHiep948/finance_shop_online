// Cấu hình nơi lưu file (mục "Storage").
namespace Fin.Infrastructure.Finance.Options
{
    /// <summary>
    /// Thư mục lưu chứng từ, file token Etsy kiểu cũ (một shop, chỉ còn đọc để chuyển sang file mới), file key + token của
    /// từng shop, file lưu trạng thái đồng bộ tự động.
    /// </summary>
    public sealed class FinanceStorageOptions
    {
        public const string SectionName = "Storage";

        public string UploadsFolder { get; set; } = "uploads";
        public string EtsyTokenFile { get; set; } = "etsy.tokens.json";
        public string EtsyShopsFile { get; set; } = "etsy.shops.json";
        public string EtsyAutoSyncFile { get; set; } = "etsy.autosync.json";
    }
}
