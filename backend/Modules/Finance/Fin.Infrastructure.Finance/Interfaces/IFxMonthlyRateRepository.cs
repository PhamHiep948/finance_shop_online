// Giao diện truy cập bảng tỷ giá tự nhập theo tháng.
using Fin.Domain.Finance.Entities;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi tỷ giá theo tháng.</summary>
    public interface IFxMonthlyRateRepository
    {
        /// <summary>Mọi tỷ giá theo tháng (yyyy-MM → 1 EUR = ? USD).</summary>
        Task<Dictionary<string, decimal>> GetAllAsync(CancellationToken cancellationToken);

        /// <summary>Tỷ giá của một tháng; không có thì null.</summary>
        Task<FxMonthlyRate?> GetAsync(string month, CancellationToken cancellationToken);

        /// <summary>Thêm tỷ giá (lưu khi commit).</summary>
        void Add(FxMonthlyRate rate);

        /// <summary>Xóa tỷ giá (lưu khi commit).</summary>
        void Remove(FxMonthlyRate rate);
    }
}
