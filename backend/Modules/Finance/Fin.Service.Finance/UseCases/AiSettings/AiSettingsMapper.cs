// Đổi cài đặt AI thành dữ liệu trả về trang web, che key chỉ còn vài ký tự cuối.
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Service.Finance.UseCases.AiSettings
{
    /// <summary>Đổi cài đặt AI thành AiSettingsResponse; key không bao giờ trả nguyên ra trang web.</summary>
    public static class AiSettingsMapper
    {
        /// <summary>Số ký tự cuối của key được hiện ra để người dùng nhận ra đang dùng key nào.</summary>
        public const int VisibleKeyChars = 4;

        /// <summary>
        /// Thứ tự thử (bỏ trống = mặc định; nhà nào chưa có trong thứ tự thì xếp sau cùng) và cài đặt của cả ba nhà theo đúng
        /// thứ tự đó, key đã che.
        /// </summary>
        public static AiSettingsResponse ToResponse(AiOptions settings)
        {
            var order = OrderOf(settings.Order);
            return new AiSettingsResponse
            {
                Order = order,
                Providers = [.. order.Select(name =>
                {
                    var provider = settings.Provider(name)!;
                    return new AiProviderSettingResponse
                    {
                        Name = name,
                        HasKey = !string.IsNullOrWhiteSpace(provider.ApiKey),
                        KeyHint = MaskKey(provider.ApiKey),
                        Model = provider.Model,
                        BaseUrl = provider.BaseUrl,
                    };
                })],
            };
        }

        /// <summary>
        /// Thứ tự thử đầy đủ: các tên trong `order` đổi về tên chuẩn (bỏ tên lạ, tên trùng), rồi thêm các nhà còn thiếu theo
        /// thứ tự mặc định, để nhà nào cũng có chỗ trong danh sách.
        /// </summary>
        public static List<string> OrderOf(IEnumerable<string> order) =>
            [.. order.Select(AiProviders.Normalize).OfType<string>().Concat(AiProviders.DefaultOrder).Distinct()];

        /// <summary>
        /// Che key: chỉ còn "••••" và 4 ký tự cuối; key ngắn (từ 8 ký tự trở xuống) thì che hết để không lộ phần lớn key;
        /// chưa có key thì chuỗi rỗng.
        /// </summary>
        public static string MaskKey(string? key)
        {
            var value = key?.Trim() ?? string.Empty;
            if (value.Length == 0)
            {
                return string.Empty;
            }
            return value.Length <= 2 * VisibleKeyChars ? "••••" : "••••" + value[^VisibleKeyChars..];
        }
    }
}
