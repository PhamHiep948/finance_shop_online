// Đọc / ghi tháng dạng yyyy-MM.
using System.Globalization;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.Services
{
    /// <summary>Chuyển đổi giữa chuỗi tháng yyyy-MM và ngày.</summary>
    public static class MonthKey
    {
        /// <summary>Đọc chuỗi yyyy-MM thành ngày đầu tháng; sai dạng thì false.</summary>
        public static bool TryParse(string? month, out DateOnly firstDay) =>
            DateOnly.TryParseExact(month + "-01", FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out firstDay);

        /// <summary>Tháng của một ngày, dạng yyyy-MM.</summary>
        public static string Of(DateOnly date) => date.ToString(FinanceConstants.MonthFormat, CultureInfo.InvariantCulture);
    }
}
