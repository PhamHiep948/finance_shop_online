// Cấu hình Etsy (mục "Etsy" trong appsettings / etsy.settings.json).
namespace Fin.Infrastructure.Finance.Options
{
    /// <summary>
    /// Key và shop id Etsy, địa chỉ quay về sau đăng nhập, tỷ giá tạm khi chưa lấy được tỷ giá ECB, % VAT EU.
    /// </summary>
    public sealed class EtsyOptions
    {
        public const string SectionName = "Etsy";

        public string ApiKey { get; set; } = string.Empty;
        public string SharedSecret { get; set; } = string.Empty;
        public string ShopId { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = "http://localhost:5000/api/v1/etsy/callback";
        public decimal EurToUsd { get; set; } = 1.087m;
        public decimal EuVatPercent { get; set; } = 19m;
        /// <summary>Thêm loại dòng Etsy Payments được tính là quảng cáo, ngoài các loại Etsy Ads / Offsite Ads có sẵn.</summary>
        public string[] AdLedgerTypes { get; set; } = [];
    }
}
