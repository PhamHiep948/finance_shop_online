// Dữ liệu thêm / sửa một khoản thu hoặc khoản chi gửi lên từ form.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>
    /// Mọi trường của khoản thu / chi trong form: thông tin chung, số tiền (trước thuế, % thuế, sau thuế) và các chi tiết.
    /// </summary>
    public sealed class LedgerEntryRequest
    {
        public string Date { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public long? CategoryId { get; set; }
        public decimal Amount { get; set; }
        public decimal TaxPercent { get; set; }
        public decimal AmountAfterTax { get; set; }
        /// <summary>Loại tiền của các số tiền đã gõ (USD / EUR); lưu đúng như gõ, không quy đổi. Để trống = USD.</summary>
        public string? CurrencyCode { get; set; }
        public string? OrderCode { get; set; }
        public string? SaleRegion { get; set; }
        public string? SalesChannel { get; set; }
        public int? ProductQty { get; set; }
        public string? Payee { get; set; }
        public string? OriginScope { get; set; }
        public string? PaymentMethod { get; set; }
        /// <summary>Trạng thái đơn (chỉ khoản thu). Thêm mới để trống = trạng thái mặc định; sửa để trống = giữ nguyên.</summary>
        public long? StatusId { get; set; }
        /// <summary>Shop của khoản; để trống = không thuộc shop nào. Khoản nhập từ Etsy luôn giữ shop đã có.</summary>
        public long? ShopId { get; set; }
        public string? ReferenceCode { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? ItemTotal { get; set; }
        public decimal? DiscountAmount { get; set; }
        public string? DiscountCode { get; set; }
        public decimal? Subtotal { get; set; }
        public decimal? ShippingAmount { get; set; }
        public decimal? TaxAmount { get; set; }
        public string? Note { get; set; }
        public string? InvoiceId { get; set; }
    }
}
