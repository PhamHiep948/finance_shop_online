// Lưu trạng thái đồng bộ Etsy tự động vào file JSON (etsy.autosync.json).
using System.Text.Json;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;

namespace Fin.Infrastructure.Finance.Storage
{
    /// <summary>Đọc / ghi trạng thái đồng bộ tự động ra file; có khóa để không đọc / ghi chồng nhau.</summary>
    public sealed class FileEtsyAutoSyncStateStore : IEtsyAutoSyncStateStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly FinanceStoragePaths _paths;
        private readonly Lock _gate = new();

        /// <summary>Nhận đường dẫn các file lưu trữ.</summary>
        public FileEtsyAutoSyncStateStore(FinanceStoragePaths paths)
        {
            _paths = paths;
        }

        /// <summary>
        /// Đọc trạng thái từ file; chưa có file thì trạng thái mặc định. File hỏng thì cũng trả trạng thái mặc định
        /// (tắt đồng bộ) thay vì làm sập tiến trình chạy nền.
        /// </summary>
        public EtsyAutoSyncState Load()
        {
            lock (_gate)
            {
                try
                {
                    return File.Exists(_paths.EtsyAutoSyncFile)
                        ? JsonSerializer.Deserialize<EtsyAutoSyncState>(File.ReadAllText(_paths.EtsyAutoSyncFile)) ?? new EtsyAutoSyncState()
                        : new EtsyAutoSyncState();
                }
                catch (Exception e) when (e is IOException or JsonException)
                {
                    return new EtsyAutoSyncState();
                }
            }
        }

        /// <summary>Ghi trạng thái ra file JSON (có xuống dòng cho dễ đọc).</summary>
        public void Save(EtsyAutoSyncState state)
        {
            lock (_gate)
            {
                File.WriteAllText(_paths.EtsyAutoSyncFile, JsonSerializer.Serialize(state, JsonOptions));
            }
        }
    }
}
