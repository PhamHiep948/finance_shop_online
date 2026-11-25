// Giao diện truy cập bảng tỷ giá tự nhập theo ngày.
using Fin.Domain.Finance.Entities;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi tỷ giá theo ngày.</summary>
    public interface IFxDailyRateRepository
    {
        /// <summary>Mọi tỷ giá theo ngày (ngày → 1 EUR = ? USD).</summary>
        Task<Dictionary<DateOnly, decimal>> GetAllAsync(CancellationToken cancellationToken);

        /// <summary>Tỷ giá của một ngày; không có thì null.</summary>
        Task<FxDailyRate?> GetAsync(DateOnly date, CancellationToken cancellationToken);

        /// <summary>Thêm tỷ giá (lưu khi commit).</summary>
        void Add(FxDailyRate rate);

        /// <summary>Xóa tỷ giá (lưu khi commit).</summary>
        void Remove(FxDailyRate rate);
    }
}
