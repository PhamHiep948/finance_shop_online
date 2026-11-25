// Quy tắc khóa sổ: kỳ nào đã khóa, hạn chỉnh sửa, câu báo lỗi.
using System.Globalization;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Microsoft.Extensions.Options;

namespace Fin.Service.Finance.Services
{
    /// <summary>
    /// Khóa sổ theo quý (mặc định) hoặc theo tháng. Hết kỳ còn được sửa thêm GraceDays ngày; sau đó mọi khoản thuộc
    /// kỳ đó không thêm, sửa, xóa hay đổi chứng từ được.
    /// </summary>
    public sealed class PeriodLockPolicy
    {
        private readonly IOptionsMonitor<PeriodLockOptions> _options;
        private readonly TimeProvider _timeProvider;

        /// <summary>Nhận cấu hình khóa sổ và đồng hồ.</summary>
        public PeriodLockPolicy(IOptionsMonitor<PeriodLockOptions> options, TimeProvider timeProvider)
        {
            _options = options;
            _timeProvider = timeProvider;
        }

        /// <summary>Ngày hôm nay theo giờ máy.</summary>
        public DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        /// <summary>Cấu hình hiện tại (đọc lại mỗi lần để nhận thay đổi).</summary>
        private PeriodLockOptions Settings => _options.CurrentValue;

        /// <summary>Khóa theo quý (mọi giá trị khác "Month").</summary>
        private bool Quarterly => !Settings.Period.Equals("Month", StringComparison.OrdinalIgnoreCase);

        /// <summary>Ngày cuối cùng còn sửa được khoản thuộc kỳ của `date`: ngày GraceDays của kỳ sau.</summary>
        public DateOnly LastEditableDay(DateOnly date) =>
            PeriodStart(date).AddMonths(Quarterly ? 3 : 1).AddDays(Math.Max(0, Settings.GraceDays) - 1);

        /// <summary>Kỳ của `date` đã khóa chưa (chỉ khi bật khóa sổ).</summary>
        public bool IsLocked(DateOnly date) => Settings.Enabled && Today > LastEditableDay(date);

        /// <summary>Như Check(DateOnly) nhưng nhận ngày dạng chữ yyyy-MM-dd; sai dạng thì coi như không khóa.</summary>
        public string? Check(string? isoDate) =>
            DateOnly.TryParseExact(isoDate, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? Check(date)
                : null;

        /// <summary>Câu báo lỗi nếu kỳ của `date` đã khóa (kèm hạn chỉnh sửa); chưa khóa thì null.</summary>
        public string? Check(DateOnly date)
        {
            if (!IsLocked(date))
            {
                return null;
            }

            var lastDay = LastEditableDay(date).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            return $"{PeriodName(date)} đã khóa sổ (chỉ được chỉnh sửa đến hết ngày {lastDay}). "
                + "Không thể thêm, sửa, xóa hay đổi chứng từ của khoản trong kỳ này.";
        }

        /// <summary>Cấu hình khóa sổ gửi cho frontend (kèm ngày hôm nay theo máy chủ).</summary>
        public PeriodLockResponse ToResponse() => new()
        {
            Enabled = Settings.Enabled,
            Period = Quarterly ? "QUARTER" : "MONTH",
            GraceDays = Math.Max(0, Settings.GraceDays),
            Today = Today.ToString(FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture),
        };

        /// <summary>Ngày đầu kỳ (quý hoặc tháng) chứa `date`.</summary>
        private DateOnly PeriodStart(DateOnly date) => new(date.Year, Quarterly ? (date.Month - 1) / 3 * 3 + 1 : date.Month, 1);

        /// <summary>Tên kỳ: "Quý 3/2026" hoặc "Tháng 7/2026".</summary>
        private string PeriodName(DateOnly date) =>
            Quarterly ? $"Quý {(date.Month - 1) / 3 + 1}/{date.Year}" : $"Tháng {date.Month}/{date.Year}";
    }
}
