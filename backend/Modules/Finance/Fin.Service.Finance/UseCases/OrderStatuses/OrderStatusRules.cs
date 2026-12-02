// Quy tắc chung của trạng thái đơn: dạng màu hợp lệ và cách chuẩn hóa màu.
using System.Text.RegularExpressions;
using Fin.Domain.Finance.Entities;

namespace Fin.Service.Finance.UseCases.OrderStatuses
{
    /// <summary>Quy tắc màu của trạng thái đơn: dạng #RRGGBB, lưu chữ in hoa.</summary>
    public static partial class OrderStatusRules
    {
        /// <summary>Màu có đúng dạng #RRGGBB không (để trống coi là hợp lệ: dùng màu mặc định).</summary>
        public static bool IsValidColor(string? color) => string.IsNullOrWhiteSpace(color) || ColorPattern().IsMatch(color.Trim());

        /// <summary>Màu đã chuẩn hóa: bỏ khoảng trắng, in hoa; để trống thì dùng màu mặc định.</summary>
        public static string NormalizeColor(string? color) =>
            string.IsNullOrWhiteSpace(color) ? OrderStatus.DefaultColor : color.Trim().ToUpperInvariant();

        /// <summary>Mẫu màu #RRGGBB.</summary>
        [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
        private static partial Regex ColorPattern();
    }
}
