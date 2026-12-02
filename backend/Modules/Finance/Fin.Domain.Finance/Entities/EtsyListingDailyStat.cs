// Entity số lượt xem / yêu thích tích lũy của một sản phẩm Etsy, ghi lại theo ngày.
namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Tổng lượt xem / yêu thích từ trước tới nay của sản phẩm, đúng như Etsy báo vào ngày đó (lần đọc cuối ngày là
    /// số giữ lại). Etsy không cho số theo khoảng thời gian, nên lượt xem của một khoảng = hiệu số của hai ngày.
    /// </summary>
    public sealed class EtsyListingDailyStat
    {
        public long ListingId { get; set; }
        /// <summary>Shop có sản phẩm này; dòng ghi trước khi có nhiều shop được gán cho shop đầu tiên khi chạy migration.</summary>
        public long? ShopId { get; set; }
        public DateOnly Date { get; set; }
        public int Views { get; set; }
        public int Favorites { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
