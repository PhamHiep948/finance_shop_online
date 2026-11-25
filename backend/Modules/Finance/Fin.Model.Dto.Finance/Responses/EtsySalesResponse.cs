// Thống kê doanh số Etsy trong một khoảng ngày.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Đơn Etsy đã thanh toán trong From..To (yyyy-MM-dd). Tiền tính bằng USD: mỗi đơn quy theo tỷ giá ngày của đơn.
    /// </summary>
    public sealed class EtsySalesResponse
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public int Orders { get; set; }
        public int Items { get; set; }
        /// <summary>Doanh thu: tiền nhận về trước thuế của các đơn (cùng cách tính với Khoản thu), quy sang USD.</summary>
        public decimal Revenue { get; set; }
        public List<EtsyListingSalesDto> Listings { get; set; } = [];
    }

    /// <summary>Số bán, số đơn và doanh thu của một sản phẩm.</summary>
    public sealed class EtsyListingSalesDto
    {
        public long ListingId { get; set; }
        public int Sold { get; set; }
        public int Orders { get; set; }
        /// <summary>Giá × số lượng các dòng của sản phẩm này (chưa trừ giảm giá, chưa cộng ship), quy sang USD.</summary>
        public decimal Revenue { get; set; }
    }
}
