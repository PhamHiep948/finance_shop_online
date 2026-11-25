// Các giá trị cố định về bán hàng: khu vực bán, kênh bán, phương thức thanh toán, loại tiền.
namespace Fin.Domain.Finance.Constants
{
    /// <summary>Giá trị cố định về bán hàng và loại tiền (USD / EUR).</summary>
    public static class SalesValues
    {
        public const string RegionInEu = "IN_EU";
        public const string RegionOutsideEu = "OUTSIDE_EU";
        public const string ChannelEtsy = "ETSY_STORE";
        public const string PaymentCreditCard = "CREDIT_CARD";
        public const string DefaultCurrency = "USD";
        public const string CurrencyEur = "EUR";

        /// <summary>
        /// Chuẩn hóa loại tiền của khoản: số tiền lưu theo loại tiền người dùng chọn, chỉ USD hoặc EUR;
        /// mọi giá trị khác (kể cả để trống) tính là USD.
        /// </summary>
        public static string CurrencyOf(string? code) =>
            string.Equals(code?.Trim(), CurrencyEur, StringComparison.OrdinalIgnoreCase) ? CurrencyEur : DefaultCurrency;

        /// <summary>Loại tiền gửi lên có hợp lệ không: để trống, USD hoặc EUR.</summary>
        public static bool IsKnownCurrency(string? code) =>
            string.IsNullOrWhiteSpace(code)
            || string.Equals(code.Trim(), DefaultCurrency, StringComparison.OrdinalIgnoreCase)
            || string.Equals(code.Trim(), CurrencyEur, StringComparison.OrdinalIgnoreCase);
    }
}
