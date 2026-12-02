// Key và token Etsy của một shop, lưu trong file etsy.shops.json trên máy.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>
    /// Thông tin bí mật của một shop: ApiKey (Keystring) và SharedSecret của app Etsy, mã shop Etsy nếu người dùng tự
    /// điền (để trống thì tự lấy khi kết nối), và token đăng nhập (null = chưa kết nối).
    /// </summary>
    public sealed class EtsyShopSecrets
    {
        public string ApiKey { get; set; } = string.Empty;
        public string SharedSecret { get; set; } = string.Empty;
        public string EtsyShopId { get; set; } = string.Empty;
        public EtsyToken? Token { get; set; }

        /// <summary>Bản sao, để người đọc sửa thoải mái mà không đụng dữ liệu đang giữ trong bộ nhớ.</summary>
        public EtsyShopSecrets Clone() => new() { ApiKey = ApiKey, SharedSecret = SharedSecret, EtsyShopId = EtsyShopId, Token = Token };
    }

    /// <summary>Token đăng nhập Etsy: access token, refresh token, thời điểm hết hạn, mã shop Etsy tự tìm được.</summary>
    public sealed record EtsyToken(string AccessToken, string RefreshToken, DateTime ExpiresAt, string? ShopId = null);
}
