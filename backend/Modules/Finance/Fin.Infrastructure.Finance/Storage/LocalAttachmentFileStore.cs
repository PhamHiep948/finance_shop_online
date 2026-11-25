// Lưu file chứng từ trên ổ đĩa của máy chủ (thư mục uploads).
using Fin.Infrastructure.Finance.Interfaces;

namespace Fin.Infrastructure.Finance.Storage
{
    /// <summary>Cài đặt IAttachmentFileStore trên ổ đĩa.</summary>
    public sealed class LocalAttachmentFileStore : IAttachmentFileStore
    {
        private readonly FinanceStoragePaths _paths;

        /// <summary>Nhận đường dẫn các nơi lưu trữ.</summary>
        public LocalAttachmentFileStore(FinanceStoragePaths paths)
        {
            _paths = paths;
        }

        /// <summary>
        /// Tạo thư mục nếu chưa có, đặt tên file ngẫu nhiên (GUID + đuôi) rồi ghi nội dung. Tên ngẫu nhiên để tên file do
        /// người dùng đặt không bao giờ lọt vào đường dẫn trên đĩa. Trả về tên đã lưu.
        /// </summary>
        public async Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken)
        {
            Directory.CreateDirectory(_paths.UploadsFolder);
            var storedName = Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
            await using var file = File.Create(GetPath(storedName));
            await content.CopyToAsync(file, cancellationToken);
            return storedName;
        }

        /// <summary>Đường dẫn đầy đủ của file; chỉ lấy phần tên để không đi ra ngoài thư mục uploads.</summary>
        public string GetPath(string storedName) => Path.Combine(_paths.UploadsFolder, Path.GetFileName(storedName));

        /// <summary>Xóa file nếu còn.</summary>
        public void Delete(string storedName)
        {
            var path = GetPath(storedName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
