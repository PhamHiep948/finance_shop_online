// Sổ tỷ giá EUR → USD: chọn tỷ giá dùng cho từng ngày.
using Fin.Infrastructure.Finance.Interfaces;

namespace Fin.Service.Finance.Services
{
    /// <summary>Nguồn của tỷ giá dùng cho một ngày: tự nhập theo ngày, theo tháng, hoặc mặc định 1.</summary>
    public enum FxRateSource
    {
        Daily,
        Monthly,
        Default,
    }

    /// <summary>
    /// Tỷ giá EUR → USD của một ngày: tỷ giá tự nhập cho ngày đó, không có thì tỷ giá tự nhập của tháng, không có nữa
    /// thì 1 EUR = 1 USD.
    /// </summary>
    public sealed class FxRateBook
    {
        private readonly IReadOnlyDictionary<string, decimal> _monthly;
        private readonly IReadOnlyDictionary<DateOnly, decimal> _daily;

        /// <summary>Tạo sổ từ tỷ giá theo tháng (yyyy-MM) và theo ngày.</summary>
        public FxRateBook(IReadOnlyDictionary<string, decimal> monthly, IReadOnlyDictionary<DateOnly, decimal>? daily = null)
        {
            _monthly = monthly;
            _daily = daily ?? new Dictionary<DateOnly, decimal>();
        }

        /// <summary>Đọc mọi tỷ giá tự nhập (tháng và ngày) từ database thành sổ tỷ giá.</summary>
        public static async Task<FxRateBook> LoadAsync(IFinanceUnitOfWork unitOfWork, CancellationToken cancellationToken) =>
            new(await unitOfWork.FxMonthlyRateRepository.GetAllAsync(cancellationToken),
                await unitOfWork.FxDailyRateRepository.GetAllAsync(cancellationToken));

        /// <summary>Tỷ giá của ngày `date` và nguồn của nó (ngày → tháng → mặc định 1).</summary>
        public (decimal Rate, FxRateSource Source) EurToUsd(DateOnly date)
        {
            if (_daily.TryGetValue(date, out var daily) && daily > 0)
            {
                return (daily, FxRateSource.Daily);
            }
            if (_monthly.TryGetValue(MonthKey.Of(date), out var monthly) && monthly > 0)
            {
                return (monthly, FxRateSource.Monthly);
            }
            return (1m, FxRateSource.Default);
        }

        /// <summary>
        /// Hệ số đổi số tiền loại `currency` sang USD vào ngày `date`; chỉ EUR được quy đổi, loại khác giữ nguyên (1).
        /// </summary>
        public decimal ToUsdRate(string currency, DateOnly date) =>
            currency.Equals("EUR", StringComparison.OrdinalIgnoreCase) ? EurToUsd(date).Rate : 1m;
    }
}
