// Một sản phẩm (listing) trên shop Etsy.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Sản phẩm Etsy: id, tên, trạng thái, link, ảnh, lượt xem / yêu thích, tồn kho, giá và loại tiền.</summary>
    public sealed class EtsyListingDto
    {
        public long ListingId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        /// <summary>Lượt xem tích lũy Etsy đếm từ khi đăng sản phẩm (Favorites tương tự cho lượt yêu thích).</summary>
        public int Views { get; set; }
        public int Favorites { get; set; }
        public int Stock { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; } = "USD";
    }
}
