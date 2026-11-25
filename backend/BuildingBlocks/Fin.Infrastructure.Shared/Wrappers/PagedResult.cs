// Kết quả trả về theo trang (danh sách + thông tin phân trang).
namespace Fin.Infrastructure.Shared.Wrappers
{
    /// <summary>Một trang dữ liệu: các dòng của trang, số trang, cỡ trang, tổng số dòng và tổng số trang.</summary>
    public sealed class PagedResult<T>
    {
        /// <summary>Tạo một trang kết quả.</summary>
        public PagedResult(IReadOnlyList<T> items, int page, int pageSize, long totalItems)
        {
            Items = items;
            Page = page;
            PageSize = pageSize;
            TotalItems = totalItems;
        }

        public IReadOnlyList<T> Items { get; }
        public int Page { get; }
        public int PageSize { get; }
        public long TotalItems { get; }
        /// <summary>Tổng số trang, tính từ tổng số dòng và cỡ trang.</summary>
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);
    }
}
