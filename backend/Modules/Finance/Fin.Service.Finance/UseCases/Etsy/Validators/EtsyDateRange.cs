// Quy tắc chung về khoảng ngày của các trang Etsy.
using System.Globalization;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.UseCases.Etsy.Validators
{
    /// <summary>Hai ngày dạng yyyy-MM-dd, cách nhau tối đa 1 năm (theo chiều nào cũng được).</summary>
    internal static class EtsyDateRange
    {
        public const int MaxDays = 366;
        public const string DateMessage = "Ngày phải có dạng yyyy-MM-dd.";
        public const string LengthMessage = "Mỗi lần xem tối đa 1 năm.";

        /// <summary>Đúng dạng yyyy-MM-dd không.</summary>
        public static bool IsDate(string? value) => TryParse(value, out _);

        /// <summary>Hai ngày cách nhau không quá 1 năm (ngày sai dạng thì để quy tắc IsDate báo).</summary>
        public static bool IsShortEnough(string? from, string? to) =>
            !TryParse(from, out var a) || !TryParse(to, out var b) || Math.Abs(b.DayNumber - a.DayNumber) <= MaxDays;

        /// <summary>Đọc ngày dạng yyyy-MM-dd.</summary>
        private static bool TryParse(string? value, out DateOnly date) =>
            DateOnly.TryParseExact(value, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
