// Giao diện lưu trạng thái đồng bộ Etsy tự động (file JSON).
using Fin.Infrastructure.Finance.Models;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi trạng thái đồng bộ tự động.</summary>
    public interface IEtsyAutoSyncStateStore
    {
        /// <summary>Đọc trạng thái đã lưu; chưa có thì trả trạng thái mặc định.</summary>
        EtsyAutoSyncState Load();

        /// <summary>Ghi trạng thái xuống file.</summary>
        void Save(EtsyAutoSyncState state);
    }
}
