// Các hằng số dùng chung của tầng nghiệp vụ.
namespace Fin.Service.Finance.Constants
{
    /// <summary>
    /// Số ngày giữ trong thùng rác, cỡ trang mặc định / tối đa, độ dài tối đa của mô tả / tên, định dạng ngày và tháng.
    /// </summary>
    public static class FinanceConstants
    {
        public const int TrashRetentionDays = 30;
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 100;
        public const int DescriptionMaxLength = 500;
        public const int NameMaxLength = 150;
        public const string IsoDateFormat = "yyyy-MM-dd";
        public const string MonthFormat = "yyyy-MM";
    }
}
