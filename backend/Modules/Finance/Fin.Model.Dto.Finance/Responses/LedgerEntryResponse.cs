// Một khoản thu / khoản chi trả về cho frontend.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Khoản thu / chi đầy đủ: thông tin chung, trạng thái đơn (khoản thu), số tiền theo loại tiền đã lưu (CurrencyCode),
    /// chi tiết, số chứng từ, thời điểm tạo / sửa / xóa, trạng thái kiểm tra (khoản chi).
    /// </summary>
    public sealed class LedgerEntryResponse
    {
        public long Id { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public long? CategoryId { get; set; }
        public decimal Amount { get; set; }
        public decimal TaxPercent { get; set; }
        public decimal AmountAfterTax { get; set; }
        public string CurrencyCode { get; set; } = string.Empty;
        public string? OrderCode { get; set; }
        public string? SaleRegion { get; set; }
        public string? SalesChannel { get; set; }
        public int? ProductQty { get; set; }
        public string? Payee { get; set; }
        public string? OriginScope { get; set; }
        public string? PaymentMethod { get; set; }
        public string? Source { get; set; }
        public long? LinkedIncomeId { get; set; }
        public long? StatusId { get; set; }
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
        public int AttachmentCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        /// <summary>Thời điểm khoản chi được đánh dấu "Đã kiểm tra" (đang khóa); null = chưa kiểm tra.</summary>
        public DateTime? CheckedAt { get; set; }
        /// <summary>Mã các mục còn thiếu để được đánh dấu kiểm tra (xem ExpenseCheck); rỗng = đủ, hoặc là khoản thu.</summary>
        public List<string> MissingForCheck { get; set; } = [];
    }
}
