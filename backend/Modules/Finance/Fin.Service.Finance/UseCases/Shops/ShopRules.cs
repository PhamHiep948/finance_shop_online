// Quy tắc chung của shop: màu nhãn, mã shop Etsy và cách dựng dữ liệu trả về.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Models;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.UseCases.OrderStatuses;

namespace Fin.Service.Finance.UseCases.Shops
{
    /// <summary>Quy tắc của shop: màu dạng #RRGGBB (giống trạng thái đơn), mã shop Etsy chỉ gồm chữ số.</summary>
    public static class ShopRules
    {
        /// <summary>Màu đã chuẩn hóa: bỏ khoảng trắng, in hoa; để trống thì dùng màu mặc định của shop.</summary>
        public static string NormalizeColor(string? color) =>
            string.IsNullOrWhiteSpace(color) ? Shop.DefaultColor : color.Trim().ToUpperInvariant();

        /// <summary>Màu đúng dạng #RRGGBB (để trống coi là hợp lệ).</summary>
        public static bool IsValidColor(string? color) => OrderStatusRules.IsValidColor(color);

        /// <summary>Mã shop Etsy để trống hoặc chỉ gồm chữ số (tối đa 20).</summary>
        public static bool IsValidEtsyShopId(string? id) =>
            string.IsNullOrWhiteSpace(id) || id.Trim() is { Length: <= 20 } t && t.All(char.IsAsciiDigit);

        /// <summary>
        /// Dựng dữ liệu trả về từ shop, số khoản đang dùng và key / token đã lưu. Không trả key: chỉ 4 ký tự cuối ApiKey.
        /// </summary>
        public static ShopResponse ToResponse(Shop shop, long used, EtsyShopSecrets? secrets)
        {
            var apiKey = secrets?.ApiKey.Trim() ?? string.Empty;
            var manual = secrets?.EtsyShopId.Trim() ?? string.Empty;
            return new ShopResponse
            {
                Id = shop.Id,
                Name = shop.Name,
                Color = shop.Color,
                Used = used,
                Configured = apiKey.Length > 0 && !string.IsNullOrWhiteSpace(secrets?.SharedSecret),
                ApiKeyHint = apiKey.Length > 0 ? "…" + apiKey[^Math.Min(4, apiKey.Length)..] : null,
                Connected = secrets?.Token is not null,
                EtsyShopId = manual.Length > 0 ? manual : secrets?.Token?.ShopId,
                ManualEtsyShopId = manual.Length > 0 ? manual : null,
            };
        }
    }
}
