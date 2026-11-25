// Hàm mở rộng cho enum.
using System.ComponentModel;
using System.Reflection;

namespace Fin.Infrastructure.Shared.Extensions
{
    /// <summary>Hàm mở rộng cho enum.</summary>
    public static class EnumExtensions
    {
        /// <summary>Lấy câu mô tả gắn bằng [Description] của giá trị enum; không có thì trả về tên giá trị.</summary>
        public static string GetDescription(this Enum value)
        {
            var member = value.GetType().GetField(value.ToString());
            return member?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? value.ToString();
        }
    }
}
