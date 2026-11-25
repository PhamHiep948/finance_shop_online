// Phí quảng cáo Etsy theo tháng và theo khoảng ngày, kèm các loại phí trong Etsy Payments.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Phí Etsy của khoảng ngày From..To (yyyy-MM-dd). Months gồm mọi tháng mà khoảng ngày chạm tới (cả tháng);
    /// các số Range* chỉ tính trong đúng các ngày đó. Types = tổng tiền theo từng loại dòng trong Etsy Payments.
    /// </summary>
    public sealed class EtsyFeesResponse
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public decimal RangeAds { get; set; }
        public decimal RangeAdsUsd { get; set; }
        public string Currency { get; set; } = "USD";
        public List<EtsyAdsMonthDto> Months { get; set; } = [];
        public List<EtsyFeeTypeDto> Types { get; set; } = [];
    }

    /// <summary>Phí quảng cáo của một tháng và trạng thái khoản chi tương ứng trong Khoản chi.</summary>
    public sealed class EtsyAdsMonthDto
    {
        public string Month { get; set; } = string.Empty;
        /// <summary>Phí quảng cáo theo loại tiền Etsy Payments: Etsy Ads + Offsite Ads − tiền Etsy hoàn lại.</summary>
        public decimal Ads { get; set; }
        public decimal EtsyAds { get; set; }
        public decimal OffsiteAds { get; set; }
        public decimal Refunds { get; set; }
        public string Currency { get; set; } = "USD";
        public decimal AdsUsd { get; set; }

        /// <summary>
        /// Số tiền và loại tiền ghi vào khoản chi quảng cáo của tháng: đúng loại tiền Etsy Payments (USD / EUR), không
        /// quy đổi. Tháng có phí bằng nhiều loại tiền, hoặc loại tiền khác USD / EUR, thì ghi số đã quy sang USD.
        /// </summary>
        public decimal StoredAmount { get; set; }

        /// <summary>Loại tiền của <see cref="StoredAmount"/>.</summary>
        public string StoredCurrency { get; set; } = "USD";

        /// <summary>Tháng đã hết chưa; tháng chưa hết vẫn có thể phát sinh thêm phí.</summary>
        public bool Complete { get; set; }
        /// <summary>
        /// Tháng đã có khoản chi chưa (kể cả khoản đã xóa). ExpenseId / ExpenseAmount / ExpenseCurrency là khoản chi đó;
        /// Edited = người dùng đã sửa tay, Deleted = đã xóa.
        /// </summary>
        public bool Imported { get; set; }
        public long? ExpenseId { get; set; }
        public decimal? ExpenseAmount { get; set; }
        public string? ExpenseCurrency { get; set; }
        public bool Edited { get; set; }
        public bool Deleted { get; set; }
    }

    /// <summary>Tổng tiền của một loại dòng trong Etsy Payments (theo loại và loại tiền).</summary>
    public sealed class EtsyFeeTypeDto
    {
        public string LedgerType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Count { get; set; }
        /// <summary>Tiền vào (+) và ra (−) của tài khoản Etsy Payments với loại này.</summary>
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "USD";
        public bool IsAds { get; set; }
    }
}
