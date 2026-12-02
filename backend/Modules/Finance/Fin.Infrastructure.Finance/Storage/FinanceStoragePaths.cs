// Đường dẫn tuyệt đối của các nơi lưu file (chứng từ, token Etsy, key của các shop, trạng thái đồng bộ).
using Fin.Infrastructure.Finance.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.Storage
{
    /// <summary>Các đường dẫn lưu trữ, tính một lần từ thư mục chạy của API.</summary>
    public sealed class FinanceStoragePaths
    {
        /// <summary>Ghép đường dẫn tương đối trong cấu hình "Storage" với thư mục chạy thành đường dẫn tuyệt đối.</summary>
        public FinanceStoragePaths(IHostEnvironment environment, IOptions<FinanceStorageOptions> options)
        {
            var root = environment.ContentRootPath;
            UploadsFolder = Path.GetFullPath(Path.Combine(root, options.Value.UploadsFolder));
            EtsyTokenFile = Path.GetFullPath(Path.Combine(root, options.Value.EtsyTokenFile));
            EtsyShopsFile = Path.GetFullPath(Path.Combine(root, options.Value.EtsyShopsFile));
            EtsyAutoSyncFile = Path.GetFullPath(Path.Combine(root, options.Value.EtsyAutoSyncFile));
        }

        public string UploadsFolder { get; }
        public string EtsyTokenFile { get; }
        public string EtsyShopsFile { get; }
        public string EtsyAutoSyncFile { get; }
    }
}
