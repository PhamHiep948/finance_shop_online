// Giao diện truy cập bảng lượt xem / yêu thích sản phẩm Etsy theo ngày.
using Fin.Domain.Finance.Entities;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi số lượt xem tích lũy của sản phẩm theo ngày.</summary>
    public interface IEtsyListingStatRepository
    {
        /// <summary>Ngày đầu tiên có ghi số; null khi chưa đọc sản phẩm lần nào.</summary>
        Task<DateOnly?> GetFirstDateAsync(CancellationToken cancellationToken);

        /// <summary>Với mỗi sản phẩm, dòng gần nhất có ngày trước hoặc bằng ngày đã cho.</summary>
        Task<List<EtsyListingDailyStat>> GetLatestAsync(DateOnly onOrBefore, CancellationToken cancellationToken);

        /// <summary>Các dòng của đúng một ngày.</summary>
        Task<List<EtsyListingDailyStat>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken);

        /// <summary>Thêm một dòng (lưu khi commit).</summary>
        void Add(EtsyListingDailyStat stat);
    }
}
