// Entity khoản thu / khoản chi: đối tượng chính của sổ thu chi.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Một khoản thu hoặc khoản chi: ngày, mô tả, danh mục, số tiền (trước thuế, % thuế, sau thuế) theo loại tiền đã
    /// chọn, thông tin bán hàng, nguồn, liên kết với khoản thu (tiền xưởng / ship), chi tiết JSON, chứng từ, và thời
    /// điểm tạo / sửa / xóa mềm.
    /// </summary>
    public sealed class LedgerEntry : BaseEntity
    {
        /// <summary>Tiền tố mã của khoản chi phí quảng cáo Etsy theo tháng: "ADS-yyyy-MM".</summary>
        public const string EtsyAdsCodePrefix = "ADS-";

        public string Kind { get; set; } = LedgerKinds.Income;
        public DateOnly Date { get; set; }
        public string Description { get; set; } = string.Empty;
        /// <summary>Danh mục; null với khoản thu chưa chọn nhóm sản phẩm (đơn nhập từ Etsy ban đầu để trống).</summary>
        public long? CategoryId { get; set; }
        public decimal Amount { get; set; }
        public decimal TaxPercent { get; set; }
        public decimal AmountAfterTax { get; set; }
        public string CurrencyCode { get; set; } = SalesValues.DefaultCurrency;
        public string? OrderCode { get; set; }
        public string? SaleRegion { get; set; }
        public string? SalesChannel { get; set; }
        public int? ProductQty { get; set; }
        public string? Payee { get; set; }
        public string? OriginScope { get; set; }
        public string? PaymentMethod { get; set; }
        public string? Source { get; set; }
        public long? LinkedIncomeId { get; set; }
        /// <summary>Trạng thái đơn (chỉ khoản thu); null với khoản chi.</summary>
        public long? StatusId { get; set; }
        /// <summary>Shop của khoản (đơn / phí quảng cáo Etsy luôn có shop; khoản thêm tay có thể không thuộc shop nào).</summary>
        public long? ShopId { get; set; }
        /// <summary>
        /// Chi tiết JSON. Dòng cũ có thể để NULL ở cột details và EF không chạy bộ đổi kiểu với NULL, nên trả về
        /// chi tiết rỗng thay vì null.
        /// </summary>
        public LedgerDetails Details
        {
            get => _details ??= new LedgerDetails();
            set => _details = value;
        }

        private LedgerDetails? _details;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }
        /// <summary>
        /// Thời điểm khoản chi được đánh dấu "Đã kiểm tra"; null = chưa kiểm tra. Đã kiểm tra thì khoản bị khóa: không sửa,
        /// xóa hay đổi chứng từ được cho đến khi bỏ kiểm tra (xem <see cref="ExpenseCheck"/>).
        /// </summary>
        public DateTime? CheckedAt { get; set; }

        public ICollection<Attachment> Attachments { get; set; } = [];

        /// <summary>Khoản đã ở trong thùng rác (đã xóa mềm).</summary>
        public bool IsDeleted => DeletedAt is not null;

        /// <summary>Khoản chi đã được đánh dấu kiểm tra và đang bị khóa.</summary>
        public bool IsChecked => CheckedAt is not null;

        /// <summary>Khoản nhập từ Etsy (đơn hàng hoặc phí quảng cáo).</summary>
        public bool IsFromEtsy => Source == EntrySources.Etsy;

        /// <summary>Khoản chi phí quảng cáo Etsy của một tháng: nhập từ Etsy nhưng sửa tay được như khoản chi thường.</summary>
        public bool IsEtsyAds => IsFromEtsy && Kind == LedgerKinds.Expense && OrderCode?.StartsWith(EtsyAdsCodePrefix, StringComparison.Ordinal) == true;

        /// <summary>Số sau thuế = trước thuế × (1 + % thuế), làm tròn 2 chữ số.</summary>
        public static decimal AfterTax(decimal amount, decimal taxPercent) =>
            decimal.Round(amount * (1 + taxPercent / 100), 2, MidpointRounding.AwayFromZero);

        /// <summary>Số trước thuế = sau thuế ÷ (1 + % thuế), làm tròn 2 chữ số.</summary>
        public static decimal BeforeTax(decimal amountAfterTax, decimal taxPercent) =>
            decimal.Round(amountAfterTax / (1 + taxPercent / 100), 2, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Gán số trước thuế, % thuế và số sau thuế. Có `keepAmountAfterTax` (&gt; 0) thì giữ đúng số sau thuế đó: đơn Etsy và
        /// tiền xưởng / ship mang số tiền thực trả / thực nhận chính xác, tính lại từ số trước thuế đã làm tròn có thể
        /// lệch 1 cent. Không có thì tự tính số sau thuế.
        /// </summary>
        public void SetAmounts(decimal amount, decimal taxPercent, decimal? keepAmountAfterTax = null)
        {
            Amount = amount;
            TaxPercent = taxPercent;
            AmountAfterTax = keepAmountAfterTax is > 0 ? keepAmountAfterTax.Value : AfterTax(amount, taxPercent);
        }

        /// <summary>Xóa mềm: chuyển khoản vào thùng rác tại thời điểm `at`.</summary>
        public void SoftDelete(DateTime at) => DeletedAt = at;

        /// <summary>Khôi phục khoản từ thùng rác.</summary>
        public void Restore() => DeletedAt = null;
    }
}
