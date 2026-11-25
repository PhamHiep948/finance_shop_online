// Lượt xem / yêu thích của sản phẩm Etsy trong một khoảng ngày.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Lượt xem và yêu thích tăng thêm trong From..To, tính từ số app ghi lại mỗi ngày.</summary>
    public sealed class EtsyListingViewsResponse
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        /// <summary>Ngày đầu tiên app ghi lại số (yyyy-MM-dd); null khi chưa ghi ngày nào.</summary>
        public string? TrackedSince { get; set; }
        /// <summary>False khi app bắt đầu ghi sau From: các ngày trước TrackedSince không tính được.</summary>
        public bool Complete { get; set; }
        public int Views { get; set; }
        public int Favorites { get; set; }
        public List<EtsyListingPeriodViewsDto> Listings { get; set; } = [];
    }

    /// <summary>Lượt xem / yêu thích tăng thêm của một sản phẩm trong khoảng ngày.</summary>
    public sealed class EtsyListingPeriodViewsDto
    {
        public long ListingId { get; set; }
        public int Views { get; set; }
        public int Favorites { get; set; }
    }
}
