// Tính phí quảng cáo Etsy từ sao kê Etsy Payments (theo tháng, theo khoảng ngày, theo loại phí).
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Models;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.Services
{
    /// <summary>
    /// Etsy không có API quảng cáo: phí quảng cáo được đọc từ sao kê Etsy Payments, nơi Etsy Ads và Offsite Ads là
    /// các loại dòng riêng.
    /// </summary>
    public static class EtsyAdsCalculator
    {
        /// <summary>Chữ nằm trong loại dòng (ledger type) cho biết dòng đó là phí quảng cáo.</summary>
        private static readonly string[] AdTypeMarkers = ["prolist", "offsite_ads", "etsy_ads", "ads_fee", "advertis", "marketing"];
        /// <summary>
        /// Cụm chữ trong mô tả cho biết dòng là quảng cáo; chỉ so đúng cụm này vì dòng bán hàng có chứa tên sản phẩm.
        /// </summary>
        private static readonly string[] AdDescriptionMarkers = ["etsy ads", "offsite ads"];

        /// <summary>
        /// Dòng sao kê có phải phí quảng cáo không: theo loại thêm trong cấu hình, theo loại dòng, hoặc theo mô tả.
        /// </summary>
        public static bool IsAds(EtsyLedgerEntry entry, IReadOnlyCollection<string> extraTypes)
        {
            var type = entry.LedgerType.ToLowerInvariant();
            var description = entry.Description.ToLowerInvariant();
            return extraTypes.Contains(entry.LedgerType, StringComparer.OrdinalIgnoreCase)
                || AdTypeMarkers.Any(type.Contains)
                || AdDescriptionMarkers.Any(description.Contains);
        }

        /// <summary>
        /// Một dòng cho mỗi tháng từ from đến to, kể cả tháng không có phí quảng cáo.
        /// Khoản phí là số âm, tiền Etsy hoàn lại là số dương, nên phí = −(tổng các dòng), tính theo loại tiền Etsy Payments.
        /// Số USD quy từng khoản phí theo tỷ giá ngày của nó (tỷ giá ngày tự nhập, không có thì theo tháng).
        /// Số ghi vào khoản chi giữ loại tiền gốc khi cả tháng chỉ có một loại tiền USD / EUR, không thì ghi số USD.
        /// </summary>
        public static List<EtsyAdsMonthDto> Months(
            IReadOnlyCollection<EtsyLedgerEntry> entries, DateOnly from, DateOnly to, DateOnly today,
            FxRateBook rates, IReadOnlyCollection<string> extraTypes)
        {
            var ads = entries.Where(e => IsAds(e, extraTypes)).ToList();
            var fallbackCurrency = entries.GroupBy(e => e.Currency).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
            var months = new List<EtsyAdsMonthDto>();
            for (var month = new DateOnly(from.Year, from.Month, 1); month <= to; month = month.AddMonths(1))
            {
                var key = MonthKey.Of(month);
                var inMonth = ads.Where(e => e.Created.Year == month.Year && e.Created.Month == month.Month).ToList();
                var spent = -inMonth.Sum(e => e.Amount);
                var charges = inMonth.Where(e => e.Amount < 0).ToList();
                var currency = inMonth.FirstOrDefault()?.Currency ?? fallbackCurrency;
                var adsUsd = decimal.Round(-inMonth.Sum(e => e.Amount * rates.ToUsdRate(e.Currency, e.Created)), 2, MidpointRounding.AwayFromZero);
                var keepCurrency = SalesValues.IsKnownCurrency(currency) && !string.IsNullOrWhiteSpace(currency)
                    && inMonth.All(e => e.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase));
                months.Add(new EtsyAdsMonthDto
                {
                    Month = key,
                    Ads = spent,
                    EtsyAds = -charges.Where(e => !IsOffsite(e)).Sum(e => e.Amount),
                    OffsiteAds = -charges.Where(IsOffsite).Sum(e => e.Amount),
                    Refunds = inMonth.Where(e => e.Amount > 0).Sum(e => e.Amount),
                    Currency = currency,
                    AdsUsd = adsUsd,
                    StoredAmount = keepCurrency ? decimal.Round(spent, 2, MidpointRounding.AwayFromZero) : adsUsd,
                    StoredCurrency = keepCurrency ? SalesValues.CurrencyOf(currency) : SalesValues.DefaultCurrency,
                    Complete = month.AddMonths(1) <= today,
                });
            }
            return months;
        }

        /// <summary>
        /// Phí quảng cáo trong đúng các ngày from..to (đã trừ tiền hoàn), theo loại tiền sao kê và theo USD (mỗi khoản
        /// phí quy theo tỷ giá ngày của nó), kèm loại tiền.
        /// </summary>
        public static (decimal Ads, decimal AdsUsd, string Currency) Range(
            IReadOnlyCollection<EtsyLedgerEntry> entries, DateOnly from, DateOnly to, FxRateBook rates, IReadOnlyCollection<string> extraTypes)
        {
            var ads = entries.Where(e => e.Created >= from && e.Created <= to && IsAds(e, extraTypes)).ToList();
            var currency = ads.FirstOrDefault()?.Currency
                ?? entries.GroupBy(e => e.Currency).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
            return (-ads.Sum(e => e.Amount),
                decimal.Round(-ads.Sum(e => e.Amount * rates.ToUsdRate(e.Currency, e.Created)), 2, MidpointRounding.AwayFromZero),
                currency);
        }

        /// <summary>Offsite Ads (trả theo đơn mà quảng cáo ngoài Etsy mang lại); quảng cáo còn lại là Etsy Ads.</summary>
        public static bool IsOffsite(EtsyLedgerEntry entry) =>
            entry.LedgerType.Contains("offsite", StringComparison.OrdinalIgnoreCase)
            || entry.Description.Contains("offsite", StringComparison.OrdinalIgnoreCase);

        /// <summary>Tổng tiền theo từng loại dòng và loại tiền trong sao kê; loại quảng cáo xếp trước.</summary>
        public static List<EtsyFeeTypeDto> Types(IReadOnlyCollection<EtsyLedgerEntry> entries, IReadOnlyCollection<string> extraTypes) =>
            entries
                .GroupBy(e => (e.LedgerType, e.Currency))
                .Select(g => new EtsyFeeTypeDto
                {
                    LedgerType = g.Key.LedgerType,
                    Currency = g.Key.Currency,
                    Description = g.First().Description,
                    Count = g.Count(),
                    Amount = g.Sum(e => e.Amount),
                    IsAds = IsAds(g.First(), extraTypes),
                })
                .OrderByDescending(t => t.IsAds)
                .ThenBy(t => t.Amount)
                .ToList();

        /// <summary>Mã đơn của khoản chi quảng cáo tháng: "ADS-yyyy-MM".</summary>
        public static string OrderCode(string month) => LedgerEntry.EtsyAdsCodePrefix + month;

        /// <summary>Ngày cuối của tháng yyyy-MM (ngày ghi khoản chi quảng cáo).</summary>
        public static DateOnly LastDay(string month)
        {
            var first = DateOnly.ParseExact(month + "-01", FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture);
            return first.AddMonths(1).AddDays(-1);
        }
    }
}
